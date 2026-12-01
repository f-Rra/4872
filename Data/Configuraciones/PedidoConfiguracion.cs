using f4872.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace f4872.Data.Configuraciones;

public class PedidoConfiguracion : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> pedido)
    {
        pedido.HasKey(x => x.IdPedido);

        pedido.Property(x => x.Cliente)
            .HasMaxLength(Pedido.MaximoCliente)
            .IsRequired();

        pedido.Property(x => x.Telefono)
            .HasMaxLength(Pedido.MaximoTelefono)
            .IsRequired();

        pedido.Property(x => x.Direccion)
            .HasMaxLength(Pedido.MaximoDireccion)
            .IsRequired();

        // el reloj lo pone Postgres y no la app: asi un pedido insertado a mano
        // tambien queda fechado, y la hora sale del mismo lugar siempre
        pedido.Property(x => x.FechaPedido)
            .HasDefaultValueSql("now()");

        pedido.Property(x => x.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
    }
}
