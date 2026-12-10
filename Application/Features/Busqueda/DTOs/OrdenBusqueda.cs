namespace Application.Features.Busqueda.DTOs;

/// <summary>
/// Valores aceptados en el parámetro orden de la búsqueda.
/// </summary>
public static class OrdenBusqueda
{
    public const string Relevancia = "relevancia";
    public const string PrecioAsc = "precio_asc";
    public const string PrecioDesc = "precio_desc";
    public const string Fecha = "fecha";
    public const string Reputacion = "reputacion";

    public static readonly IReadOnlyList<string> Todos = [Relevancia, PrecioAsc, PrecioDesc, Fecha, Reputacion];
}
