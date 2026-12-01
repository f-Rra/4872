using f4872.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace f4872.Tests;

// Los tests contra un PostgreSQL de verdad. La base en memoria de EF Core no aplica restricciones,
// claves foráneas ni migraciones: estos sí, y por eso hay que tenerlos aparte.
//
// Se activan con la variable F4872_TEST_POSTGRES, que trae la conexión a un servidor (usuario con
// permiso para crear bases). Sin ella se saltean y no molestan a nadie; el CI la define con un
// PostgreSQL que levanta él mismo.
public static class PostgresReal
{
    public const string Variable = "F4872_TEST_POSTGRES";

    public static string? Servidor => Environment.GetEnvironmentVariable(Variable);

    // Una base nueva para cada test: no se pisan entre sí ni dejan nada para el siguiente.
    public static async Task<BaseDescartable> Crear()
    {
        var baseDescartable = new BaseDescartable(Servidor!);
        await using var contexto = baseDescartable.Contexto();
        await contexto.Database.MigrateAsync();
        return baseDescartable;
    }
}

public sealed class FactConPostgresAttribute : FactAttribute
{
    public FactConPostgresAttribute()
    {
        if (PostgresReal.Servidor is null)
        {
            Skip = $"Falta la variable {PostgresReal.Variable} con la conexión a un PostgreSQL.";
        }
    }
}

public sealed class BaseDescartable : IAsyncDisposable
{
    private readonly string _servidor;
    private readonly string _nombre = "f4872_test_" + Guid.NewGuid().ToString("N");

    public BaseDescartable(string servidor)
    {
        _servidor = servidor;
        Cadena = new NpgsqlConnectionStringBuilder(servidor) { Database = _nombre }.ConnectionString;
    }

    public string Cadena { get; }

    // Un contexto nuevo cada vez: lo que se lee después de guardar tiene que salir de la base,
    // no de lo que el contexto de antes todavía recuerda.
    public Contexto Contexto() =>
        new(new DbContextOptionsBuilder<Contexto>().UseNpgsql(Cadena).Options);

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var conexion = new NpgsqlConnection(_servidor);
        await conexion.OpenAsync();
        await using var borrar = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_nombre}\" WITH (FORCE)", conexion);
        await borrar.ExecuteNonQueryAsync();
    }
}
