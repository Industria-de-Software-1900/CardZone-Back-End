using System;
using System.Net;

namespace Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UsuarioId { get; }
    Guid ObtenerUsuarioIdObligatorio();

    /// <summary>IP del cliente de la solicitud actual (para la auditoría HU-15.1); null si no se conoce.</summary>
    IPAddress? DireccionIp { get; }
}
