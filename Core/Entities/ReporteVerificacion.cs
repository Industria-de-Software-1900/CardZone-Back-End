using Core.Enums;

namespace Core.Entities;

/// <summary>Tabla reporte_verificacion (HU-04.2): resultado de la revisión, uno por solicitud.</summary>
public class ReporteVerificacion
{
    public const int LongitudMaximaNotas = 1000;

    private ReporteVerificacion() { }

    public Guid Id { get; private set; }
    public Guid SolicitudId { get; private set; }
    public Guid VerificadorId { get; private set; }
    public string CondicionAsignada { get; private set; } = string.Empty;
    public Autenticidad Autenticidad { get; private set; }
    public string? Notas { get; private set; }
    public string Fotos { get; private set; } = "[]";
    public DateTimeOffset CreadoEn { get; private set; }

    public static ReporteVerificacion Crear(
        Guid solicitudId,
        Guid verificadorId,
        string condicionAsignada,
        Autenticidad autenticidad,
        string? notas,
        DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        SolicitudId = solicitudId,
        VerificadorId = verificadorId,
        CondicionAsignada = condicionAsignada,
        Autenticidad = autenticidad,
        Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim(),
        CreadoEn = ahora
    };
}
