using System;
using Application.Features.Catalogos.DTOs;
using CardZone.Application.Features.Catalogos.Interfaces;

namespace CardZone.Application.Features.Catalogos.Services;

public class CatalogoCiudadesService : ICatalogoCiudadesService
{
    private static readonly IReadOnlyList<CiudadDto> Ciudades =
    [
        new("tegucigalpa", "Tegucigalpa", "Francisco Morazán"),
        new("comayaguela", "Comayagüela", "Francisco Morazán"),
        new("san-pedro-sula", "San Pedro Sula", "Cortés"),
        new("choloma", "Choloma", "Cortés"),
        new("puerto-cortes", "Puerto Cortés", "Cortés"),
        new("villanueva", "Villanueva", "Cortés"),
        new("la-ceiba", "La Ceiba", "Atlántida"),
        new("tela", "Tela", "Atlántida"),
        new("el-progreso", "El Progreso", "Yoro"),
        new("choluteca", "Choluteca", "Choluteca"),
        new("comayagua", "Comayagua", "Comayagua"),
        new("siguatepeque", "Siguatepeque", "Comayagua"),
        new("danli", "Danlí", "El Paraíso"),
        new("juticalpa", "Juticalpa", "Olancho"),
        new("catacamas", "Catacamas", "Olancho"),
        new("santa-rosa-de-copan", "Santa Rosa de Copán", "Copán"),
        new("roatan", "Roatán", "Islas de la Bahía")
    ];

    public IReadOnlyList<CiudadDto> ObtenerCiudades() => Ciudades;
}
