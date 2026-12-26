using HackMaster.Domain;
using static HackMaster.Domain.Tests.CreationSample;

namespace HackMaster.Domain.Tests;

/// <summary>Guardar y leer un personaje a medio crear (F010, US4, FR-009).</summary>
public sealed class StoredCreationTests
{
    private static CharacterCreation Full() => Creation() with
    {
        Step = 9,
        Alignment = "Neutral",
        Sex = CharacterSex.Female,
        Race = "elfo-gris",
        Classes = ["guerrero", "ladron"],
        Trades = [new(Ability.INT, Ability.FUE)],
        Sacrifices = new Dictionary<Ability, int> { [Ability.SAB] = 2 },
        Lowered = new Dictionary<Ability, int> { [Ability.CON] = 1 },
        Fractions = new Dictionary<Ability, int> { [Ability.FUE] = 3 },
        Entries = [new(4, "Repetir", -1, Reroll: true), new(4, "Noble", 2, 1)],
        QuirksRolled = true,
        DeclaredQuirks = 1,
        Quirks = [new("Tuerto", true, 6)],
        Skills = [Bought("colocar-trampas", new SkillImprovement(3, 2), null)],
        Talents = ["vista-aguda"],
        Allowed = ["algo"],
    };

    [Fact]
    public void Everything_Written_Comes_Back__FR009()
    {
        var json = StoredData.Write(new PendingCreationFile(0, Full()));
        var read = StoredData.ReadCreation(json);

        Assert.Null(read.Error);
        Assert.Equal(json, StoredData.Write(read.Value!));
        Assert.Contains("\"schemaVersion\": 1", json, StringComparison.Ordinal);
        Assert.Equal(Rules.Evaluate(Full()).PointsLeft, Rules.Evaluate(read.Value!.Creation!).PointsLeft);
        Assert.Null(read.Value.Creation!.Skills[0].Rolls[1]);
    }

    [Fact]
    public void Nothing_Saved_Is_No_Creation__FR009()
    {
        Assert.Null(StoredData.ReadCreation(null).Value!.Creation);
        Assert.Null(StoredData.ReadCreation(StoredData.Write(PendingCreationFile.Empty)).Value!.Creation);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{\"creation\":{}}")]
    [InlineData("{\"schemaVersion\":99,\"creation\":null}")]
    [InlineData("{\"schemaVersion\":1,\"creation\":{\"id\":\"a\",\"rolls\":null,\"startedAt\":\"2026-12-26T10:00:00Z\",\"updatedAt\":\"2026-12-26T10:00:00Z\"}}")]
    [InlineData("{\"schemaVersion\":1,\"creation\":{\"id\":\"a\",\"skills\":[null],\"startedAt\":\"2026-12-26T10:00:00Z\",\"updatedAt\":\"2026-12-26T10:00:00Z\"}}")]
    public void Damaged_Or_Newer_Data_Is_An_Error__Constitution_V(string json)
    {
        var read = StoredData.ReadCreation(json);

        Assert.Null(read.Value);
        Assert.NotNull(read.Error);
    }
}
