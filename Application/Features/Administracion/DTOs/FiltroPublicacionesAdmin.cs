namespace Application.Features.Administracion.DTOs;

/// <summary>Filtros de GET /admin/publicaciones. Desde/Hasta aplican a la fecha de creación.</summary>
public class FiltroPublicacionesAdmin : FiltroPaginadoAdmin
{
    /// <summary>Parte del título.</summary>
    public string? Texto { get; init; }
    public string? Estado { get; init; }
    public Guid? VendedorId { get; init; }

    /// <summary>Incluye las publicaciones eliminadas por sus dueños (por defecto no).</summary>
    public bool IncluirEliminadas { get; init; }
}
