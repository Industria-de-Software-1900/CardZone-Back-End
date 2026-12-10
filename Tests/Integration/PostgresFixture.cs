using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace CardZone.Tests.Integration;

/// <summary>
/// Postgres real en Docker con 01_schema.sql y 02_seed_base.sql aplicados.
/// Los scripts se buscan en CARDZONE_BD_SCRIPTS o, si no está, en la ruta local de desarrollo.
/// </summary>
public class PostgresFixture : IAsyncLifetime
{
    private const string RutaScriptsLocal = "/home/edgar/Escritorio/CARDZONE/BD/CardZone-DataBase_PostgreSQL";

    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:16").Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public virtual async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        ConnectionString = new NpgsqlConnectionStringBuilder(_contenedor.GetConnectionString())
        {
            SearchPath = "cardzone"
        }.ConnectionString;

        var rutaScripts = Environment.GetEnvironmentVariable("CARDZONE_BD_SCRIPTS") ?? RutaScriptsLocal;
        await EjecutarScriptAsync(Path.Combine(rutaScripts, "01_schema.sql"));
        await EjecutarScriptAsync(Path.Combine(rutaScripts, "02_seed_base.sql"), soloCatalogos: true);
    }

    public Task DisposeAsync() => _contenedor.DisposeAsync().AsTask();

    public AppDbContext CrearDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options);

    public async Task EjecutarSqlAsync(string sql)
    {
        await using var conexion = new NpgsqlConnection(ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Ejecuta el script desde su primer BEGIN: lo anterior (CREATE DATABASE de la base local)
    /// no aplica porque el contenedor ya entrega la base creada.
    /// Con soloCatalogos corta antes de los datos demo (protegidos con cardzone.entorno = 'dev')
    /// para que cada test cargue solo sus propios datos.
    /// </summary>
    private async Task EjecutarScriptAsync(string ruta, bool soloCatalogos = false)
    {
        if (!File.Exists(ruta))
        {
            throw new FileNotFoundException(
                $"No se encontró el script '{ruta}'. Define CARDZONE_BD_SCRIPTS con la carpeta de CardZone-DataBase_PostgreSQL.");
        }

        var sql = await File.ReadAllTextAsync(ruta);
        var inicio = sql.IndexOf("\nBEGIN;", StringComparison.Ordinal);
        if (inicio >= 0)
            sql = sql[(inicio + 1)..];

        if (soloCatalogos)
            sql = CortarAntesDeDatosDemo(sql);

        await EjecutarSqlAsync(sql);
    }

    private static string CortarAntesDeDatosDemo(string sql)
    {
        var guarda = sql.IndexOf("cardzone.entorno", StringComparison.Ordinal);
        if (guarda < 0)
            return sql;

        var bloque = sql.LastIndexOf("DO $$", guarda, StringComparison.Ordinal);
        return sql[..(bloque >= 0 ? bloque : guarda)] + "\nCOMMIT;";
    }
}
