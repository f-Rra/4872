using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using f4872.Controllers;
using f4872.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace f4872.Tests;

// El tope de pedidos por dirección del checkout, y lo que lee el cliente cuando lo alcanza.
public class LimiteDelCheckoutTests
{
    private static HttpContext Desde(string direccion)
    {
        var contexto = new DefaultHttpContext();
        contexto.Connection.RemoteIpAddress = IPAddress.Parse(direccion);
        return contexto;
    }

    private static bool Pasa(PartitionedRateLimiter<HttpContext> limite, string direccion)
    {
        using var permiso = limite.AttemptAcquire(Desde(direccion));
        return permiso.IsAcquired;
    }

    [Fact]
    public void Checkout_DespuesDeDiezPedidosSeguidos_FrenaEsaDireccion()
    {
        using var limite = PartitionedRateLimiter.Create<HttpContext, string>(LimiteDelCheckout.Particion);

        for (var i = 0; i < 10; i++)
        {
            Assert.True(Pasa(limite, "203.0.113.10"));
        }

        Assert.False(Pasa(limite, "203.0.113.10"));
    }

    [Fact]
    public void Checkout_ElTopeDeUnaDireccionNoFrenaAOtra()
    {
        using var limite = PartitionedRateLimiter.Create<HttpContext, string>(LimiteDelCheckout.Particion);

        for (var i = 0; i < 11; i++)
        {
            Pasa(limite, "203.0.113.10");
        }

        Assert.True(Pasa(limite, "203.0.113.20"));
    }

    [Fact]
    public void Checkout_ElPostDeLaTiendaTieneElLimitePuesto()
    {
        var atributo = typeof(TiendaController)
            .GetMethod(nameof(TiendaController.Confirmar))!
            .GetCustomAttributes(typeof(EnableRateLimitingAttribute), false)
            .Cast<EnableRateLimitingAttribute>()
            .Single();

        Assert.Equal(LimiteDelCheckout.Politica, atributo.PolicyName);
    }

    [Fact]
    public async Task Checkout_AlLlegarAlTope_ContestaUnErrorQueLaPantallaPuedeMostrar()
    {
        var contexto = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        var cuerpo = new MemoryStream();
        contexto.Response.Body = cuerpo;

        await LimiteDelCheckout.Responder(contexto.Response, CancellationToken.None);

        var json = JsonDocument.Parse(cuerpo.ToArray());
        Assert.Contains("muchos pedidos", json.RootElement.GetProperty("error").GetString());
        Assert.Equal("600", contexto.Response.Headers.RetryAfter.ToString());
    }
}
