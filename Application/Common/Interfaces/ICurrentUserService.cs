using System;

namespace Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UsuarioId { get; }
    Guid ObtenerUsuarioIdObligatorio();
}
