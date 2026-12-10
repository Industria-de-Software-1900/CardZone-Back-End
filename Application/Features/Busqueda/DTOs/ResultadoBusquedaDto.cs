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
    VendedorResumenDto Vendedor);

public record VendedorResumenDto(
    Guid Id,
    string NombreUsuario,
    decimal? PromedioVendedor,
    bool IdentidadVerificada);
