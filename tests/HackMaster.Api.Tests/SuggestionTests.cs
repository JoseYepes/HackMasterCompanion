using System.Net;
using System.Text.Json;
using HackMaster.Domain;

namespace HackMaster.Api.Tests;

/// <summary>
/// Buzón de sugerencias (F021) contra un GitHub falso. Usan la cuenta de administración, que no necesita leer su
/// invitación de la base de datos: así corren sin el emulador.
/// </summary>
public class SuggestionTests
{
    private readonly TestTokens _tokens = new();
    private readonly FakeGitHub _gitHub = new();
    private readonly ManualTime _time = new();

    private DataApi Api(bool open = true) =>
        new(_tokens.Validator(), null!, new ApiSettings { AdminAccountIds = [EmulatorFixture.AdminOid] }, open ? _gitHub.Box() : null, _time);

    private string Auth(string name = "Ana") => _tokens.Bearer(EmulatorFixture.AdminOid, EmulatorFixture.AdminEmail, name);

    private static Suggestion New(string text = "Falta un botón", bool withName = false, byte[]? image = null) =>
        new(Guid.NewGuid().ToString("N"), text, "fichas", "a1b2c3d", withName, image);

    private static string Json(Suggestion suggestion) => JsonSerializer.Serialize(suggestion, DataApi.JsonOptions);

    private static string? Error(ApiResult result) => JsonDocument.Parse(result.Json!).RootElement.GetProperty("error").GetString();

    private string IssueBody => _gitHub.Requests[^1].Body.GetProperty("body").GetString()!;

    [Fact]
    public async Task A_Suggestion_Becomes_An_Issue_With_Its_Image__F021_US1_1()
    {
        var suggestion = New("Falta un botón\nEn la ficha", image: [0xFF, 0xD8, 0xFF, 1]);

        var result = await Api().SuggestAsync(Auth(), Json(suggestion));

        Assert.Equal(204, result.Status);
        Assert.Equal(2, _gitHub.Requests.Count);
        Assert.Equal((HttpMethod.Put, $"https://api.github.com/repos/{FakeGitHub.Repository}/contents/capturas/{suggestion.Id}.jpg"), (_gitHub.Requests[0].Method, _gitHub.Requests[0].Path));
        Assert.Equal(suggestion.Image, Convert.FromBase64String(_gitHub.Requests[0].Body.GetProperty("content").GetString()!));
        Assert.Equal((HttpMethod.Post, $"https://api.github.com/repos/{FakeGitHub.Repository}/issues"), (_gitHub.Requests[1].Method, _gitHub.Requests[1].Path));
        Assert.Equal("Falta un botón", _gitHub.Requests[1].Body.GetProperty("title").GetString());
        Assert.Contains("Falta un botón\nEn la ficha", IssueBody, StringComparison.Ordinal);
        Assert.Contains("`/fichas`", IssueBody, StringComparison.Ordinal);
        Assert.Contains("`a1b2c3d`", IssueBody, StringComparison.Ordinal);
        Assert.Contains("Web: pruebas", IssueBody, StringComparison.Ordinal);
        Assert.Contains($"capturas/{suggestion.Id}.jpg", IssueBody, StringComparison.Ordinal);
        Assert.All(_gitHub.Raw, request => Assert.Equal("Bearer " + FakeGitHub.Token, request.Headers.Authorization!.ToString()));
    }

    [Fact]
    public async Task Neither_Email_Nor_Account_Travel_And_The_Name_Only_If_Chosen__F021_FR003()
    {
        await Api().SuggestAsync(Auth("Ana"), Json(New()));
        Assert.DoesNotContain("Ana", IssueBody, StringComparison.Ordinal);

        await Api().SuggestAsync(Auth("Ana"), Json(New(withName: true)));
        Assert.Contains("Nombre: `Ana`", IssueBody, StringComparison.Ordinal);

        // Una cuenta sin nombre se llama como su correo.
        await Api().SuggestAsync(Auth(EmulatorFixture.AdminEmail), Json(New(withName: true)));
        Assert.All(_gitHub.Requests, request =>
        {
            Assert.DoesNotContain(EmulatorFixture.AdminEmail, request.Body.GetRawText(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(EmulatorFixture.AdminOid, request.Body.GetRawText(), StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task The_Text_Cannot_Leave_Its_Literal_Block__F021_EdgeCases()
    {
        await Api().SuggestAsync(Auth("A`na\n# Hola"), Json(New("Hola @alguien\n````\n# Título", withName: true)));

        var lines = IssueBody.Split('\n');
        Assert.Equal("`````text", lines[0]);
        Assert.Equal("`````", lines[4]);
        Assert.Contains("- Nombre: `A'na # Hola`", lines);
    }

    [Fact]
    public void The_Title_Is_The_First_Line_Shortened__F021_US2_1()
    {
        Assert.Equal("Dos palabras", SuggestionBox.Title("\n  \n Dos \t palabras\nOtra"));
        var title = SuggestionBox.Title(new string('x', 200));
        Assert.Equal(80, title.Length);
        Assert.EndsWith("…", title, StringComparison.Ordinal);
        // Los emojis se conservan y no se parten por la mitad.
        Assert.Equal("Dado 🎲 roto", SuggestionBox.Title("Dado 🎲 roto"));
        Assert.Equal("👍", SuggestionBox.Title("👍"));
        Assert.Equal(new string('x', 78) + "…", SuggestionBox.Title(new string('x', 78) + "🎲🎲"));
        // Un texto sin nada visible no hace fallar el envío.
        Assert.Equal("Sugerencia", SuggestionBox.Title("\u200B"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"id\":\"x\"}")]
    [InlineData("{\"image\":\"%%%\"}")]
    public async Task Bad_Requests_Never_Reach_GitHub__F021_FR005(string body)
    {
        Assert.Equal(400, (await Api().SuggestAsync(Auth(), body)).Status);
        Assert.Empty(_gitHub.Requests);
    }

    [Fact]
    public async Task Without_Session_Or_Too_Big_Nothing_Is_Sent__F021_FR005()
    {
        Assert.Equal(401, (await Api().SuggestAsync(null, Json(New()))).Status);
        Assert.Equal(413, (await Api().SuggestAsync(Auth(), new string(' ', Suggestion.MaxBodyChars + 1))).Status);
        Assert.Empty(_gitHub.Requests);
    }

    [Fact]
    public async Task A_Full_Size_Image_Fits_In_The_Request__F021_FR005()
    {
        byte[] image = [0xFF, 0xD8, 0xFF, .. new byte[Suggestion.MaxImageBytes - 3]];

        Assert.Equal(204, (await Api().SuggestAsync(Auth(), Json(New(new string('ñ', Suggestion.MaxTextLength), image: image)))).Status);
    }

    [Fact]
    public async Task Five_Per_Hour_And_The_Same_One_Only_Once__F021_FR005()
    {
        var api = Api();
        var first = New();
        Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(first))).Status);
        Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(first))).Status);
        Assert.Single(_gitHub.Requests);

        for (var i = 1; i < Suggestion.MaxPerHour; i++)
        {
            Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(New()))).Status);
        }

        Assert.Equal(429, (await api.SuggestAsync(Auth(), Json(New()))).Status);
        Assert.Equal(Suggestion.MaxPerHour, _gitHub.Requests.Count);

        _time.Now += TimeSpan.FromHours(1);
        Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(New()))).Status);
    }

    [Fact]
    public async Task Text_With_Only_Symbols_Arrives_And_Counts__F021_FR005()
    {
        var api = Api();
        foreach (var text in new[] { "👍", "\u200B" })
        {
            Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(New(text, image: [0xFF, 0xD8, 0xFF])))).Status);
        }

        Assert.Equal(4, _gitHub.Requests.Count);
    }

    [Fact]
    public async Task While_The_First_Try_Is_Running_The_Second_Does_Not_Claim_Success__F021_FR006()
    {
        var api = Api();
        var suggestion = New();
        _gitHub.Held = new();
        _gitHub.IssueStatus = HttpStatusCode.BadGateway;
        var first = api.SuggestAsync(Auth(), Json(suggestion));

        var second = await api.SuggestAsync(Auth(), Json(suggestion));
        Assert.Equal((409, "in-progress"), (second.Status, Error(second)));

        _gitHub.Held.SetResult();
        Assert.Equal(503, (await first).Status);
        _gitHub.IssueStatus = HttpStatusCode.Created;
        Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(suggestion))).Status);
    }

    [Fact]
    public async Task A_Rate_Limit_Is_Not_An_Expired_Key__F021_FR006()
    {
        _gitHub.RateLimited = true;

        Assert.Equal("unavailable", Error(await Api().SuggestAsync(Auth(), Json(New()))));
    }

    [Fact]
    public async Task A_Failed_Send_Can_Be_Repeated_And_Does_Not_Count__F021_FR006()
    {
        var api = Api();
        var suggestion = New(image: [0xFF, 0xD8, 0xFF]);
        _gitHub.IssueStatus = HttpStatusCode.BadGateway;
        for (var i = 0; i <= Suggestion.MaxPerHour; i++)
        {
            Assert.Equal((503, "unavailable"), ((await api.SuggestAsync(Auth(), Json(suggestion))) is var failed ? failed.Status : 0, Error(failed)));
        }

        _gitHub.Down = true;
        Assert.Equal(503, (await api.SuggestAsync(Auth(), Json(suggestion))).Status);

        // La captura ya estaba subida de antes.
        _gitHub.Down = false;
        _gitHub.ImageStatus = HttpStatusCode.UnprocessableEntity;
        _gitHub.IssueStatus = HttpStatusCode.Created;
        Assert.Equal(204, (await api.SuggestAsync(Auth(), Json(suggestion))).Status);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task An_Expired_Key_Says_The_Box_Is_Closed__F021_FR006(HttpStatusCode status)
    {
        _gitHub.ImageStatus = status;

        var result = await Api().SuggestAsync(Auth(), Json(New(image: [0xFF, 0xD8, 0xFF])));

        Assert.Equal((503, "suggestions-closed"), (result.Status, Error(result)));
        Assert.Single(_gitHub.Requests);
    }

    [Fact]
    public async Task Without_Key_The_Rest_Works_And_The_Application_Knows_It__F021_FR006()
    {
        Assert.Equal("suggestions-closed", Error(await Api(open: false).SuggestAsync(Auth(), Json(New()))));
        Assert.Contains("\"suggestions\":false", (await Api(open: false).MeAsync(Auth())).Json, StringComparison.Ordinal);
        Assert.Contains("\"suggestions\":true", (await Api().MeAsync(Auth())).Json, StringComparison.Ordinal);

        using var http = new HttpClient();
        Assert.Null(SuggestionBox.Create(http, null, "x", null));
        Assert.Null(SuggestionBox.Create(http, "a/b", " ", null));
        Assert.Null(SuggestionBox.Create(http, "a/b/../../otro", "x", null));
        Assert.NotNull(SuggestionBox.Create(http, "a/b", "x", null));
    }

    [Fact]
    public void The_Key_Is_A_Secure_Parameter_And_Only_Comes_From_A_Secret__F021_FR008()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "HackMaster.slnx")))
        {
            root = root.Parent!;
        }

        foreach (var name in new[] { "main", "pruebas" })
        {
            var bicep = File.ReadAllText(Path.Combine(root.FullName, "infra", name + ".bicep")).ReplaceLineEndings("\n");
            Assert.Contains("@secure()\nparam suggestionsToken string = ''", bicep, StringComparison.Ordinal);
        }

        foreach (var name in new[] { "azure", "pruebas" })
        {
            var workflow = File.ReadAllText(Path.Combine(root.FullName, ".github", "workflows", name + ".yml"));
            Assert.Contains("SUGGESTIONS_TOKEN: ${{ secrets.SUGGESTIONS_TOKEN }}", workflow, StringComparison.Ordinal);
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
