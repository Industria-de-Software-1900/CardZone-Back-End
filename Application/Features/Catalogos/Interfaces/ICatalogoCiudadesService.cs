using System;
using Application.Features.Catalogos.DTOs;

namespace CardZone.Application.Features.Catalogos.Interfaces;

public interface ICatalogoCiudadesService
{
    IReadOnlyList<CiudadDto> ObtenerCiudades();
}
