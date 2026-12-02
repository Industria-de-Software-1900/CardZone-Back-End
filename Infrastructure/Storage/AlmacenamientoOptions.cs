using System;

namespace Infrastructure.Storage;

public class AlmacenamientoOptions
{
    public const string SectionName = "Almacenamiento";

    public string CarpetaRaizWeb { get; set; } = "wwwroot";
    public string SubcarpetaPublica { get; set; } = "uploads";
    public string PublicBaseUrl { get; set; } = "http://localhost:5075";
}
