using Bunit;
using HackMaster.Web.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Marca del entorno de pruebas (F028, specs/013-entorno-pruebas/contracts/entornos.md).</summary>
public sealed class TestEnvironmentNoticeTests : BunitContext
{
    [Fact]
    public void Test_Environment_Shows_The_Notice__F028_FR007()
    {
        Services.AddSingleton<IWebAssemblyHostEnvironment>(new HostEnvironment("Pruebas"));

        var notice = Render<TestEnvironmentNotice>().Find("[data-testid=test-environment]");

        Assert.Contains("Entorno de pruebas", notice.TextContent);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void Other_Environments_Show_Nothing__F028_FR007(string environment)
    {
        Services.AddSingleton<IWebAssemblyHostEnvironment>(new HostEnvironment(environment));

        Assert.Empty(Render<TestEnvironmentNotice>().Markup.Trim());
    }

    private sealed record HostEnvironment(string Environment) : IWebAssemblyHostEnvironment
    {
        public string BaseAddress => "http://localhost/";
    }
}
