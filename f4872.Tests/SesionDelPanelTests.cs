using System.Security.Claims;
using f4872.Helpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace f4872.Tests;

// Cambiar la clave del panel tiene que cerrar las sesiones que se abrieron con la anterior.
public class SesionDelPanelTests
{
    private const string Esquema = CookieAuthenticationDefaults.AuthenticationScheme;

    private static async Task<CookieValidatePrincipalContext> Revisar(ClaimsPrincipal sesion, string? claveDeHoy)
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddDataProtection();
        servicios.AddAuthentication(Esquema).AddCookie();
        servicios.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Panel:Clave"] = claveDeHoy })
            .Build());

        var contexto = new CookieValidatePrincipalContext(
            new DefaultHttpContext { RequestServices = servicios.BuildServiceProvider() },
            new AuthenticationScheme(Esquema, null, typeof(CookieAuthenticationHandler)),
            new CookieAuthenticationOptions(),
            new AuthenticationTicket(sesion, Esquema));

        await SesionDelPanel.Revisar(contexto);
        return contexto;
    }

    [Theory]
    [InlineData("clave-de-prueba", true)]
    [InlineData("clave-de-pruebo", false)]  // mismo largo, otra letra
    [InlineData("clave", false)]            // más corta
    [InlineData("clave-de-prueba ", false)] // un espacio de más
    [InlineData("Clave-de-prueba", false)]  // otra mayúscula
    [InlineData("", false)]
    public void Ingreso_SoloPasaLaClaveExacta(string tecleada, bool pasa) =>
        Assert.Equal(pasa, SesionDelPanel.Coincide(tecleada, "clave-de-prueba"));

    [Fact]
    public async Task Sesion_ConLaMismaClave_SigueAbierta()
    {
        var contexto = await Revisar(SesionDelPanel.Abrir("clave-de-prueba"), "clave-de-prueba");

        Assert.NotNull(contexto.Principal);
    }

    [Fact]
    public async Task Sesion_DespuesDeCambiarLaClave_SeCierraYBorraLaCookie()
    {
        var contexto = await Revisar(SesionDelPanel.Abrir("clave-de-prueba"), "otra-clave-de-prueba");

        Assert.Null(contexto.Principal);
        Assert.Contains("expires=Thu, 01 Jan 1970", contexto.HttpContext.Response.Headers.SetCookie.ToString());
    }

    [Fact]
    public async Task Sesion_SinHuella_ComoLasAbiertasAntesDeEsteCambio_SeCierra()
    {
        var vieja = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "vendedor")], Esquema));

        var contexto = await Revisar(vieja, "clave-de-prueba");

        Assert.Null(contexto.Principal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Sesion_SinClaveConfigurada_NoVale(string? claveDeHoy) =>
        Assert.False(SesionDelPanel.SigueValiendo(SesionDelPanel.Abrir("clave-de-prueba"), claveDeHoy));
}
