namespace Application.Features.Publicaciones.Interfaces;

public interface IPedidoReadRepository
{
    Task<bool> TienePedidoEnCursoAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
