namespace Application.Features.Administracion.DTOs;

/// <summary>Filtros de GET /admin/transacciones. UsuarioId es quien paga.</summary>
public class FiltroTransaccionesAdmin : FiltroPaginadoAdmin
{
    public string? Concepto { get; init; }
    public string? Estado { get; init; }
    public Guid? UsuarioId { get; init; }
}
