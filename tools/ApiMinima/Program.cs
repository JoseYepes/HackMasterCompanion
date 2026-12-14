using Microsoft.Extensions.Hosting;

// Prueba de diagnóstico: sin ajustes, sin base de datos y sin autenticación.
var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .Build();

await host.RunAsync();
