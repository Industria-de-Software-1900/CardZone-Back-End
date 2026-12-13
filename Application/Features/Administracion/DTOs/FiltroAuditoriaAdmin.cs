namespace Application.Features.Administracion.DTOs;

/// <summary>Filtros de GET /admin/auditoria por administrador y fecha.</summary>
public class FiltroAuditoriaAdmin : FiltroPaginadoAdmin
{
    public Guid? AdminId { get; init; }
}
