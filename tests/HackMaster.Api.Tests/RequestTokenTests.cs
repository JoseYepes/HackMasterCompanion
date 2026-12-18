using HackMaster.Api.Auth;
using HackMaster.Domain.Sync;
using Microsoft.Azure.Functions.Worker.Http;

namespace HackMaster.Api.Tests;

/// <summary>De qué cabecera lee la API el token (contracts/api.md; T004).</summary>
public class RequestTokenTests
{
    [Fact]
    public void Token_Is_Read_From_Its_Own_Header__F006_T004()
    {
        var headers = new HttpHeadersCollection();
        headers.Add(ApiHeaders.Token, "Bearer abc");

        Assert.Equal("Bearer abc", RequestToken.From(headers));
    }

    [Fact]
    public void Authorization_Is_Ignored_Because_Static_Web_Apps_Replaces_It__F006_T004()
    {
        var headers = new HttpHeadersCollection();
        headers.TryAddWithoutValidation("Authorization", "Bearer de-la-static-web-app");

        Assert.Null(RequestToken.From(headers));
    }
}
