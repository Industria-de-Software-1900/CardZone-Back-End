using CardZone.Infrastructure.Persistence;
using Core.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CardZone.Tests.Infrastructure.Persistence;

/// <summary>HU-15.1: el modelo EF de destacados se construye y apunta a las tablas y columnas del script.</summary>
public class ModeloAdministracionTests
{
    private static AppDbContext CrearDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=modelo")
            .UseSnakeCaseNamingConvention()
            .Options);

    [Fact]
    public void Modelo_Destacados_MapeaTablasYColumnas()
    {
        // Arrange
        using var db = CrearDbContext();

        // Act
        var destacado = db.Model.FindEntityType(typeof(Destacado))!;
        var paquete = db.Model.FindEntityType(typeof(PaqueteDestacado))!;

        // Assert
        destacado.GetTableName().Should().Be("destacado");
        destacado.GetSchema().Should().Be("cardzone");
        destacado.GetProperties().Select(p => p.GetColumnName()).Should().BeEquivalentTo(
            "id", "publicacion_id", "paquete_id", "transaccion_id", "inicio", "fin", "vistas", "contactos", "estado");
        paquete.GetTableName().Should().Be("paquete_destacado");
        paquete.GetProperties().Select(p => p.GetColumnName()).Should().BeEquivalentTo(
            "id", "nombre", "dias", "clave_precio", "activo");
    }
}
