namespace Application.Common.Interfaces;

public interface IAsignadorRolesUsuario
{
    Task AgregarRolAsync(Guid usuarioId, string rol, CancellationToken cancellationToken = default);
}
