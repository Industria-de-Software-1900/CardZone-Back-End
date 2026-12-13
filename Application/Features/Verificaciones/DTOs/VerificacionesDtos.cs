namespace Application.Features.Verificaciones.DTOs;

public record VendedorVerificacionDto(Guid Id, string NombreUsuario);

/// <summary>Solicitud en la cola del verificador. Tipo es Carta o Videojuego (guía de condiciones).</summary>
public record VerificacionPendienteDto(
    Guid Id,
    Guid PublicacionId,
    string Titulo,
    string? FotoUrl,
    string Tipo,
    string CondicionDeclarada,
    string Estado,
    DateTimeOffset SolicitadaEn,
    VendedorVerificacionDto Vendedor);

public record FotoVerificacionDto(string Url, bool EsReverso, short Orden);

public record DetalleVerificacionDto(
    Guid Id,
    Guid PublicacionId,
    string Titulo,
    string? Descripcion,
    string Tipo,
    string CondicionDeclarada,
    string Estado,
    DateTimeOffset SolicitadaEn,
    VendedorVerificacionDto Vendedor,
    IReadOnlyList<FotoVerificacionDto> Fotos);

/// <summary>Query de GET /verificaciones/pendientes (?pagina=&amp;tamano=).</summary>
public class ListarVerificacionesPendientesQuery
{
    public int Pagina { get; init; } = 1;
    public int Tamano { get; init; } = 20;
}

/// <summary>
/// Reporte del verificador. Si es auténtico, CondicionVerificada es obligatoria (código de la guía del tipo);
/// si no, Observaciones explica el motivo (mínimo 10 caracteres).
/// </summary>
public record RegistrarReporteRequest(bool Autentico, string? CondicionVerificada, string? Observaciones);
