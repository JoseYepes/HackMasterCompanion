using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace ApiMinima;

/// <summary>Única función de la prueba: responde «hola» en /api/hola.</summary>
public static class HelloFunction
{
    [Function("Hello")]
    public static async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "hola")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("hola");
        return response;
    }
}
