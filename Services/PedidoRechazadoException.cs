namespace f4872.Services;

// Un pedido que no puede entrar por una regla de la tienda. El mensaje lo lee el
// cliente tal cual, así que solo se lanza con un texto escrito para él.
//
// Es un tipo propio y no InvalidOperationException porque esa también la lanzan
// EF Core y .NET, con textos internos que no pueden llegar a la pantalla.
public sealed class PedidoRechazadoException : Exception
{
    public PedidoRechazadoException(string mensaje) : base(mensaje)
    {
    }
}
