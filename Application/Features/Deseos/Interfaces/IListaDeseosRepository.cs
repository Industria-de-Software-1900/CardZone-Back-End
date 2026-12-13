using Core.Entities;

namespace Application.Features.Deseos.Interfaces;

public interface IListaDeseosRepository
{
    /// <summary>Vendedor de la publicación; null si no existe o está eliminada.</summary>
    Task<Guid?> ObtenerVendedorPublicacionVigenteAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    Task<bool> ExisteAsync(Guid usuarioId, Guid publicacionId, CancellationToken cancellationToken = default);

    void Agregar(ListaDeseo deseo);

    /// <summary>Deseo con seguimiento; null si el usuario no tenía esa publicación.</summary>
    Task<ListaDeseo?> ObtenerAsync(Guid usuarioId, Guid publicacionId, CancellationToken cancellationToken = default);

    void Eliminar(ListaDeseo deseo);
}
