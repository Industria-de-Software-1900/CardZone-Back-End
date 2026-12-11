namespace Application.Common.Options;

/// <summary>
/// Lado máximo en píxeles por uso de imagen (sección "Imagenes").
/// </summary>
public class ProcesamientoImagenesOptions
{
    public const string SectionName = "Imagenes";

    public int LadoMaximoPerfil { get; set; } = 512;
    public int LadoMaximoPublicacion { get; set; } = 1600;
}
