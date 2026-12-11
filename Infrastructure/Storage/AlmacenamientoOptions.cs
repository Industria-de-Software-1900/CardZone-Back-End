using System;

namespace Infrastructure.Storage;

public class AlmacenamientoOptions
{
    public const string SectionName = "Almacenamiento";

    public const string ProveedorR2 = "R2";
    public const string ProveedorLocal = "Local";

    /// <summary>R2 (por defecto) o Local (disco, solo para desarrollo sin internet).</summary>
    public string Proveedor { get; set; } = ProveedorR2;

    public string CarpetaRaizWeb { get; set; } = "wwwroot";
    public string SubcarpetaPublica { get; set; } = "uploads";
    public string PublicBaseUrl { get; set; } = "http://localhost:5075";
}
