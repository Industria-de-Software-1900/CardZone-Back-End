namespace Application.Features.Busqueda.DTOs;

public record ResultadoBusquedaDto(
    Guid Id,
    string Titulo,
    decimal? Precio,
    string Modalidad,
    string CondicionDeclarada,
    string? CondicionVerificada,
    string Ciudad,
    string? FotoPrincipal,
    DateTimeOffset CreadoEn,
    VendedorBusquedaDto Vendedor);

/// <summary>Vendedor en un resultado de búsqueda: nombre, promedio y si verificó su identidad.</summary>
public record VendedorBusquedaDto(
    Guid Id,
    string NombreUsuario,
    decimal? PromedioVendedor,
    bool IdentidadVerificada);
