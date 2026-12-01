using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace f4872.Helpers;

// La sesión del panel vale mientras la clave sea la misma con la que se abrió.
//
// La cookie dura un mes y se renueva sola, así que sin esto cambiar la clave no
// echaba a nadie: un teléfono perdido seguía adentro para siempre. La cookie
// lleva una huella de la clave y cada pedido la compara con la de hoy. Va
// cifrada, como todo lo que viaja en ella.
public static class SesionDelPanel
{
    private const string Huella = "4872.huella";

    // Se comparan las huellas y no las claves. La comparación es de tiempo fijo:
    // una común corta en la primera letra distinta, y esa diferencia, medida
    // muchas veces, deja adivinar la clave. La de tiempo fijo igual contesta
    // enseguida si los largos difieren, y las huellas miden siempre lo mismo.
    public static bool Coincide(string tecleada, string clave) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(tecleada)),
            SHA256.HashData(Encoding.UTF8.GetBytes(clave)));

    public static ClaimsPrincipal Abrir(string clave) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "vendedor"), new Claim(Huella, HuellaDe(clave))],
            CookieAuthenticationDefaults.AuthenticationScheme));

    public static bool SigueValiendo(ClaimsPrincipal? sesion, string? clave) =>
        !string.IsNullOrWhiteSpace(clave) && sesion?.FindFirstValue(Huella) == HuellaDe(clave);

    // Lo llama el middleware de la cookie en cada pedido que trae una.
    public static async Task Revisar(CookieValidatePrincipalContext contexto)
    {
        var clave = contexto.HttpContext.RequestServices
            .GetRequiredService<IConfiguration>()["Panel:Clave"];

        if (SigueValiendo(contexto.Principal, clave))
        {
            return;
        }

        contexto.RejectPrincipal();
        // además de rechazarla, se borra: si no, vuelve a llegar en cada pedido
        await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static string HuellaDe(string clave) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clave)));
}
