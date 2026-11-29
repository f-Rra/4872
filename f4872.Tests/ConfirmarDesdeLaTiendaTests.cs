using f4872.Controllers;
using f4872.Data;
using f4872.Services;
using f4872.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static f4872.Tests.DatosDePrueba;

namespace f4872.Tests;

// Lo que el checkout le contesta al navegador: el mensaje de una regla sí, el de un error interno no.
public class ConfirmarDesdeLaTiendaTests
{
    private static TiendaController CrearTienda(Contexto contexto) =>
        new(contexto, CrearPedidos(contexto), new RecetaService(contexto));

    private static PedidoNuevo UnaMargarita() => new()
    {
        Cliente = "Lucía Fernández",
        Telefono = "11 5555-0101",
        Direccion = "Av. Siempreviva 742, Palermo",
        Items = new() { ["p1"] = 1 }
    };

    [Fact]
    public async Task Confirmar_SiUnaReglaRechazaElPedido_Devuelve400()
    {
        using var contexto = ConCarta();
        var datos = UnaMargarita();
        datos.Cliente = "";

        var respuesta = await CrearTienda(contexto).Confirmar(datos);

        var rechazo = Assert.IsType<BadRequestObjectResult>(respuesta);
        Assert.Contains("Falta tu nombre.", rechazo.Value!.ToString());
    }

    [Fact]
    public async Task Confirmar_SiFallaAlgoInterno_NoLeMuestraElErrorAlCliente()
    {
        var contexto = ConCarta();
        var tienda = CrearTienda(contexto);
        // un contexto cerrado lanza ObjectDisposedException, que hereda de InvalidOperationException
        contexto.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => tienda.Confirmar(UnaMargarita()));
    }
}
