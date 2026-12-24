using System.Text.Json;
using System.Text.RegularExpressions;

namespace HackMaster.Api.Tests;

/// <summary>
/// Comprobaciones de la infraestructura (F006 FR-013, constitución VII): etiqueta en todo recurso,
/// solo niveles gratuitos y ningún secreto en los archivos de <c>infra/</c>.
/// </summary>
public partial class InfraTests
{
    private static readonly string Infra = Path.Combine(RepoRoot(), "infra");

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "HackMaster.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("No se encuentra la raíz del repositorio.");
    }

    private static string Main => File.ReadAllText(Path.Combine(Infra, "main.bicep"));

    /// <summary>Cada declaración <c>resource</c> con su cuerpo, hasta la siguiente.</summary>
    private static IEnumerable<(string Name, string Type, string Body)> Resources(string bicep)
    {
        var matches = ResourceRegex().Matches(bicep);
        for (var i = 0; i < matches.Count; i++)
        {
            var end = i + 1 < matches.Count ? matches[i + 1].Index : bicep.Length;
            yield return (matches[i].Groups[1].Value, matches[i].Groups[2].Value, bicep[matches[i].Index..end]);
        }
    }

    [Fact]
    public void Every_Taggable_Resource_Has_The_Project_Tag__F006_FR013()
    {
        Assert.Contains("proyecto: 'hackmaster'", Main);
        var resources = Resources(Main).ToList();
        Assert.NotEmpty(resources);
        foreach (var (name, type, body) in resources.Where(r => !r.Type.EndsWith("/config", StringComparison.Ordinal)))
        {
            Assert.True(body.Contains("tags: tags", StringComparison.Ordinal), $"{name} ({type}) no lleva la etiqueta proyecto=hackmaster.");
        }
    }

    [Fact]
    public void Only_Free_Tiers_Are_Used__F006_FR013()
    {
        var main = Main;
        Assert.Contains("enableFreeTier: true", main);
        Assert.Contains("name: 'Free'", main);
        Assert.DoesNotContain("autoscale", main, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("EnableServerless", main, StringComparison.Ordinal);
        foreach (Match throughput in ThroughputRegex().Matches(main))
        {
            Assert.True(int.Parse(throughput.Groups[1].Value) <= 1000, "Más de 1000 RU/s sale del nivel gratuito de Cosmos DB.");
        }
    }

    [Fact]
    public void Budget_Exists_With_Alerts__F006_FR013()
    {
        var budget = File.ReadAllText(Path.Combine(Infra, "budget.bicep"));

        Assert.Contains("Microsoft.Consumption/budgets", budget);
        Assert.Contains("thresholdType: 'Actual'", budget);
        Assert.Contains("thresholdType: 'Forecasted'", budget);
    }

    [Fact]
    public void Infra_Files_Contain_No_Secrets_Or_Emails__F006_FR014()
    {
        foreach (var file in Directory.EnumerateFiles(Infra, "*", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            Assert.False(EmailRegex().IsMatch(text), $"{Path.GetFileName(file)} contiene un correo.");
            Assert.DoesNotContain("AccountKey=", text, StringComparison.Ordinal);
            Assert.False(KeyRegex().IsMatch(text), $"{Path.GetFileName(file)} parece contener una clave.");
        }
    }

    [Fact]
    public void Cosmos_Data_Stays_In_Sweden_Central__F014_FR003()
    {
        // La política de privacidad dice que los datos se guardan en Centro de Suecia (Suecia).
        var main = Main;
        Assert.Contains("param dataLocation string = 'swedencentral'", main);
        var cosmos = Resources(main).Single(r => r.Type == "Microsoft.DocumentDB/databaseAccounts");
        Assert.Contains("location: dataLocation", cosmos.Body);
        Assert.Contains("locationName: dataLocation", cosmos.Body);
    }

    [Fact]
    public void Api_Runs_In_East_US_2__F014_FR003()
    {
        // Static Web Apps con API gestionada solo admite 5 regiones; la única europea (westeurope)
        // no acepta clientes nuevos. La política de privacidad dice «Este de Estados Unidos 2».
        var main = Main;
        Assert.Contains("param location string = 'eastus2'", main);
        var site = Resources(main).Single(r => r.Type == "Microsoft.Web/staticSites");
        Assert.Contains("location: location", site.Body);
    }

    [Fact]
    public void Empty_Admin_List_Is_Not_Sent_As_App_Setting__F006_T040()
    {
        // Comprobado el 2026-12-14: con ADMIN_ACCOUNT_IDS vacío, Static Web Apps no despliega
        // ninguna API («Failed to deploy the Azure Functions»). La API ya trata su ausencia
        // como lista vacía (ApiSettings.SplitList).
        var settings = Resources(Main).Single(r => r.Type == "Microsoft.Web/staticSites/config");
        Assert.Contains("empty(adminAccountIds) ? {} : { ADMIN_ACCOUNT_IDS: adminAccountIds }", settings.Body);
        Assert.DoesNotContain("\n    ADMIN_ACCOUNT_IDS:", settings.Body.Replace("\r\n", "\n"));
    }

    [Fact]
    public void Both_Databases_Fit_In_The_Free_Throughput__F028_FR009()
    {
        // Los 1000 RU/s gratuitos son de la cuenta: se suman las bases de los dos entornos.
        Assert.Equal(600, Throughput(Main));
        Assert.Equal(400, Throughput(TestEnvironment));
    }

    [Fact]
    public void Test_Environment_Never_Touches_User_Resources__F028_FR006()
    {
        var resources = Resources(TestEnvironment).ToList();
        var account = resources.Single(r => r.Type == "Microsoft.DocumentDB/databaseAccounts");
        Assert.Matches(@"^resource\s+\w+\s+'[^']+'\s+existing\s*=", account.Body);

        // Solo puede declarar la cuenta (existente), su propia base con sus contenedores y su propia web.
        var database = resources.Single(r => r.Type == "Microsoft.DocumentDB/databaseAccounts/sqlDatabases");
        Assert.Contains("name: 'hackmaster-pruebas'", database.Body);
        foreach (var container in resources.Where(r => r.Type.EndsWith("/containers", StringComparison.Ordinal)))
        {
            Assert.Contains($"parent: {database.Name}\n", container.Body.Replace("\r\n", "\n"));
        }

        var site = resources.Single(r => r.Type == "Microsoft.Web/staticSites");
        Assert.Contains("name: 'hackmaster-pruebas'", site.Body);
        var settings = resources.Single(r => r.Type == "Microsoft.Web/staticSites/config");
        Assert.Contains($"parent: {site.Name}\n", settings.Body.Replace("\r\n", "\n"));
        Assert.Contains($"COSMOS_DATABASE: {database.Name}.name", settings.Body);
        Assert.Contains("empty(adminAccountIds) ? {} : { ADMIN_ACCOUNT_IDS: adminAccountIds }", settings.Body);
    }

    [Fact]
    public void Test_Environment_Is_Free_And_Tagged__F028_FR009()
    {
        Assert.Contains("proyecto: 'hackmaster'", TestEnvironment);
        Assert.DoesNotContain("autoscale", TestEnvironment, StringComparison.OrdinalIgnoreCase);
        var created = Resources(TestEnvironment)
            .Where(r => !r.Type.EndsWith("/config", StringComparison.Ordinal) && !r.Body.Contains(" existing ", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(4, created.Count);
        Assert.All(created, r => Assert.Contains("tags: tags", r.Body));
        var site = created.Single(r => r.Type == "Microsoft.Web/staticSites");
        Assert.Contains("name: 'Free'", site.Body);
        Assert.Contains("tier: 'Free'", site.Body);
    }

    [Fact]
    public void Test_Site_Serves_Internal_Addresses_And_Is_Not_Indexed__F028_FR012()
    {
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(Infra, "pruebas", "staticwebapp.config.json")));
        var root = config.RootElement;
        Assert.Equal("/index.html", root.GetProperty("navigationFallback").GetProperty("rewrite").GetString());
        Assert.Contains("noindex", root.GetProperty("globalHeaders").GetProperty("X-Robots-Tag").GetString());
        Assert.Equal("dotnet-isolated:10.0", root.GetProperty("platform").GetProperty("apiRuntime").GetString());
    }

    [Theory]
    [InlineData("pruebas.yml", "develop")]
    [InlineData("pages.yml", "main")]
    [InlineData("azure.yml", "main")]
    public void Each_Environment_Is_Published_Only_From_Its_Branch__F028_FR002_FR003(string file, string branch)
    {
        var workflow = Workflow(file);
        var branches = BranchesRegex().Matches(workflow).Select(m => m.Groups[1].Value.Trim()).ToList();
        Assert.Equal([branch], branches);
        // Lanzado a mano desde otra rama tampoco publica.
        Assert.Contains($"github.ref == 'refs/heads/{branch}'", workflow);
        // Sin las comprobaciones de ci.yml no se publica (FR-004).
        Assert.Contains("uses: ./.github/workflows/ci.yml", workflow);
        Assert.Contains("needs: verify", workflow);
    }

    [Fact]
    public void Pull_Requests_To_Both_Branches_Are_Verified__F028_FR004()
    {
        Assert.Equal("main, develop", BranchesRegex().Match(Workflow("ci.yml")).Groups[1].Value.Trim());
    }

    [Fact]
    public void Free_Throughput_Is_Checked_Before_Creating_Test_Resources__F028_FR009()
    {
        // Crear 400 RU/s con la base de los usuarios aún en 1000 costaría dinero (research R2).
        var workflow = Workflow("pruebas.yml");
        var check = workflow.IndexOf("az cosmosdb sql database throughput show", StringComparison.Ordinal);
        var create = workflow.IndexOf("infra/pruebas.bicep", StringComparison.Ordinal);
        Assert.InRange(check, 0, create);
        Assert.Contains("-gt 600", workflow);
        // Una respuesta que no sea un número también para el flujo.
        Assert.Contains("=~ ^[0-9]+$", workflow);
    }

    [Fact]
    public void Users_Deployment_Stops_If_Both_Databases_Would_Exceed_The_Free_Tier__F028_FR009()
    {
        // Volver a 1000 RU/s en main con la base de pruebas ya creada costaría dinero cada mes.
        var workflow = Workflow("azure.yml");
        var check = workflow.IndexOf("--name hackmaster-pruebas", StringComparison.Ordinal);
        Assert.InRange(check, 0, workflow.IndexOf("--template-file infra/main.bicep", StringComparison.Ordinal));
        Assert.Contains("-gt 1000", workflow);
    }

    [Fact]
    public void Api_Has_No_Default_Database__F028_FR006()
    {
        // La clave de Cosmos es de toda la cuenta: sin el ajuste, la API de pruebas no puede acabar en la
        // base de los usuarios.
        var program = File.ReadAllText(Path.Combine(RepoRoot(), "src", "HackMaster.Api", "Program.cs"));
        Assert.Contains("Setting(\"COSMOS_DATABASE\")", program);
        Assert.DoesNotContain("\"hackmaster\"", program);
        Assert.Contains("COSMOS_DATABASE: database.name", Main);
    }

    [Fact]
    public void Test_Site_Checks_Cannot_Be_Skipped_In_CI__F028_FR004()
    {
        // Sin la variable, las pruebas del sitio se omiten y el trabajo quedaría en verde.
        Assert.Contains("HACKMASTER_PUBLISHED_PRUEBAS_DIR: ${{ github.workspace }}/publish-pruebas/wwwroot", Workflow("ci.yml"));
    }

    // azure.yml solo publica la API: no hay versión de la web que esperar.
    [Theory]
    [InlineData("pages.yml", "build")]
    [InlineData("azure.yml", null)]
    [InlineData("pruebas.yml", "deploy")]
    public void Every_Publication_Is_Checked_At_Its_Real_Address__F017_FR004(string file, string? versionFrom)
    {
        var lines = Workflow(file).Split('\n').Select(line => line.Trim()).ToList();

        Assert.Contains("uses: ./.github/workflows/live.yml", lines);
        if (versionFrom is not null)
        {
            // Sin la versión no se espera y se podría dar por buena la web anterior.
            Assert.Contains("version: ${{ needs." + versionFrom + ".outputs.version }}", lines);
            Assert.Contains(lines, line => line.StartsWith("version: ${{ steps.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Every_Browser_Test_Category_Runs_In_A_Workflow__F017()
    {
        // Una categoría que no ejecuta ningún trabajo se omitiría siempre, con todo en verde.
        var tests = Directory.EnumerateDirectories(Path.Combine(RepoRoot(), "tests", "HackMaster.Web.Tests"))
            .Where(folder => Path.GetFileName(folder) is not ("bin" or "obj"))
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories));
        var categories = tests.SelectMany(file => CategoryRegex().Matches(File.ReadAllText(file))).Select(match => match.Groups[1].Value).Distinct().ToList();
        var workflows = Workflow("ci.yml") + Workflow("live.yml");

        Assert.Contains("Timed", categories);
        Assert.All(categories, category => Assert.Matches($@"(?m)^\s*(- categoria: |run: bash tools/tests/run-category\.sh ){category}\b", workflows));
    }

    [Fact]
    public void No_Workflow_Defines_A_Version_Variable__F017()
    {
        // .NET toma la variable VERSION como versión de los proyectos y no los puede restaurar.
        foreach (var file in Directory.EnumerateFiles(Path.Combine(RepoRoot(), ".github", "workflows"), "*.yml"))
        {
            Assert.False(VersionVariableRegex().IsMatch(File.ReadAllText(file)), $"{Path.GetFileName(file)} define VERSION.");
        }
    }

    private static string TestEnvironment => File.ReadAllText(Path.Combine(Infra, "pruebas.bicep"));

    private static string Workflow(string name) => File.ReadAllText(Path.Combine(RepoRoot(), ".github", "workflows", name));

    private static int Throughput(string bicep) => ThroughputRegex().Matches(bicep).Sum(m => int.Parse(m.Groups[1].Value));

    [GeneratedRegex(@"branches:\s*\[([^\]]*)\]")]
    private static partial Regex BranchesRegex();

    [GeneratedRegex(@"^resource\s+(\w+)\s+'([^@']+)@", RegexOptions.Multiline)]
    private static partial Regex ResourceRegex();

    [GeneratedRegex(@"^\s+VERSION:|\bVERSION=", RegexOptions.Multiline)]
    private static partial Regex VersionVariableRegex();

    [GeneratedRegex(@"\[Trait\(""Category"", ""(\w+)""\)\]")]
    private static partial Regex CategoryRegex();

    [GeneratedRegex(@"throughput:\s*(\d+)")]
    private static partial Regex ThroughputRegex();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"[A-Za-z0-9+/]{60,}={0,2}")]
    private static partial Regex KeyRegex();
}
