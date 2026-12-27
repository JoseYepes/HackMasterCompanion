using HackMaster.Api;
using HackMaster.Api.Auth;
using HackMaster.Api.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

// Punto de entrada de las funciones (modelo aislado). Los ajustes vienen de Azure (ApiSettings).
static string Setting(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Falta el ajuste {name}.");

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        var settings = new ApiSettings
        {
            AdminAccountIds = ApiSettings.SplitList(Environment.GetEnvironmentVariable("ADMIN_ACCOUNT_IDS")),
            AllowedOrigins = ApiSettings.SplitList(Environment.GetEnvironmentVariable("ALLOWED_ORIGINS")),
            Password = AccessPassword.Create(Environment.GetEnvironmentVariable("ACCESS_PASSWORD"), Environment.GetEnvironmentVariable("ACCESS_HINT")),
        };
        services.AddSingleton(settings);
        services.AddSingleton(new Cors(settings.AllowedOrigins));

        services.AddSingleton(_ =>
        {
            var authority = Setting("AUTH_AUTHORITY").TrimEnd('/');
            var metadata = new ConfigurationManager<OpenIdConnectConfiguration>(
                authority + "/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever { RequireHttps = true });
            return new TokenValidator(metadata.GetConfigurationAsync, Setting("AUTH_AUDIENCE"), metadata.RequestRefresh);
        });

        services.AddSingleton(_ => CosmosStore.CreateClient(Setting("COSMOS_ENDPOINT"), Setting("COSMOS_KEY")));
        services.AddSingleton(sp => CosmosStore.Create(
            sp.GetRequiredService<Microsoft.Azure.Cosmos.CosmosClient>(),
            // Sin valor por defecto: la clave es de toda la cuenta y hay una base por entorno (F028).
            Setting("COSMOS_DATABASE")));
        // Sin repositorio o sin clave no hay buzón de sugerencias, y todo lo demás funciona igual (F021).
        if (SuggestionBox.Create(
            // Son dos llamadas como mucho, y la respuesta tiene que llegar antes de que se corte la petición.
            new HttpClient { Timeout = TimeSpan.FromSeconds(15) },
            Environment.GetEnvironmentVariable("SUGGESTIONS_REPOSITORY"),
            Environment.GetEnvironmentVariable("SUGGESTIONS_TOKEN"),
            Environment.GetEnvironmentVariable("SUGGESTIONS_ORIGIN")) is { } box)
        {
            services.AddSingleton(box);
        }

        services.AddSingleton<DataApi>();
    })
    .Build();

await host.RunAsync();
