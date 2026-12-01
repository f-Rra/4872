using f4872.Models;
using f4872.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static f4872.Tests.DatosDePrueba;

namespace f4872.Tests;

// Lo que la base en memoria no puede decir. Ver PostgresReal.
public class PostgresRealTests
{
    [FactConPostgres]
    public async Task Migraciones_AplicanDesdeCero_YElModeloNoTieneCambiosPendientes()
    {
        await using var basePostgres = await PostgresReal.Crear();
        await using var contexto = basePostgres.Contexto();

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        // Si el modelo cambió y falta la migración, esto lo marca antes de que lo haga Railway
        Assert.False(contexto.Database.HasPendingModelChanges());
    }

    [FactConPostgres]
    public async Task Confirmar_GuardaElPedidoCompletoYLaBaseLePoneLaFecha()
    {
        await using var basePostgres = await PostgresReal.Crear();
        await using (var carga = basePostgres.Contexto())
        {
            CargarLaCarta(carga);
        }

        int id;
        await using (var contexto = basePostgres.Contexto())
        {
            id = await CrearPedidos(contexto).Confirmar(new PedidoNuevo
            {
                Cliente = "Lucía Fernández",
                Telefono = "11 5555-0101",
                Direccion = "Av. Siempreviva 742, Palermo",
                Items = new() { ["p1|1"] = 2, ["p4"] = 1 }
            });
        }

        await using var lectura = basePostgres.Contexto();
        var pedido = await lectura.Pedidos
            .Include(x => x.Items).ThenInclude(x => x.Quitados)
            .SingleAsync(x => x.IdPedido == id);

        Assert.Equal(26400m, pedido.Total);
        Assert.Equal(EstadoPedido.Nuevo, pedido.Estado);
        Assert.Equal(2, pedido.Items.Count);
        // la albahaca que se sacó de la margarita quedó guardada
        Assert.Equal("Albahaca", Assert.Single(pedido.Items.SelectMany(x => x.Quitados)).Ingrediente);
        // la fecha la puso now() de PostgreSQL, en UTC
        Assert.InRange(pedido.FechaPedido.ToUniversalTime(), DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow.AddMinutes(1));
    }

    [FactConPostgres]
    public async Task Confirmar_ConUnNombreMasLargoQueLaColumna_RechazaYNoLlegaAFallarLaBase()
    {
        await using var basePostgres = await PostgresReal.Crear();
        await using (var carga = basePostgres.Contexto())
        {
            CargarLaCarta(carga);
        }

        await using var contexto = basePostgres.Contexto();
        var datos = new PedidoNuevo
        {
            Cliente = new string('a', 61),
            Telefono = "11 5555-0101",
            Direccion = "Av. Siempreviva 742, Palermo",
            Items = new() { ["p1"] = 1 }
        };

        await Assert.ThrowsAsync<f4872.Services.PedidoRechazadoException>(() => CrearPedidos(contexto).Confirmar(datos));
    }

    [FactConPostgres]
    public async Task LaBase_NoGuardaUnItemDeUnProductoQueNoExiste()
    {
        await using var basePostgres = await PostgresReal.Crear();
        await using var contexto = basePostgres.Contexto();
        contexto.Pedidos.Add(UnPedidoConUnItem(idProducto: 999, cantidad: 1));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ((PostgresException)error.InnerException!).SqlState);
    }

    [FactConPostgres]
    public async Task LaBase_NoGuardaUnItemConCantidadCero()
    {
        await using var basePostgres = await PostgresReal.Crear();
        await using (var carga = basePostgres.Contexto())
        {
            CargarLaCarta(carga);
        }

        await using var contexto = basePostgres.Contexto();
        contexto.Pedidos.Add(UnPedidoConUnItem(idProducto: Margarita, cantidad: 0));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());

        Assert.Equal(PostgresErrorCodes.CheckViolation, ((PostgresException)error.InnerException!).SqlState);
    }

    private static Pedido UnPedidoConUnItem(int idProducto, int cantidad) => new()
    {
        Cliente = "Lucía Fernández",
        Telefono = "11 5555-0101",
        Direccion = "Av. Siempreviva 742, Palermo",
        Estado = EstadoPedido.Nuevo,
        Items = { new ItemPedido { IdProducto = idProducto, Cantidad = cantidad, PrecioUnitario = 9800m } }
    };
}
