using System.Threading.RateLimiting;

namespace f4872.Helpers;

// Cuántos pedidos puede mandar una misma dirección. El checkout no pide cuenta
// ni clave: sin un tope, un script llena el panel de pedidos falsos y el
// teléfono de avisos.
//
// Diez cada diez minutos deja de sobra para quien pide, se equivoca en un dato
// o vuelve a mandar porque algo se acabó. Cuentan también los rechazados.
public static class LimiteDelCheckout
{
    public const string Politica = "checkout";
    public const int Pedidos = 10;
    public static readonly TimeSpan Ventana = TimeSpan.FromMinutes(10);

    public static RateLimitPartition<string> Particion(HttpContext contexto) =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexto.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Pedidos,
                Window = Ventana,
                QueueLimit = 0
            });

    // En JSON y con «error», que es lo que checkout.js le muestra al cliente.
    public static Task Responder(HttpResponse respuesta, CancellationToken corte)
    {
        respuesta.Headers.RetryAfter = ((int)Ventana.TotalSeconds).ToString();
        return respuesta.WriteAsJsonAsync(
            new { error = "Mandaste muchos pedidos seguidos. Esperá unos minutos y probá de nuevo." }, corte);
    }
}
