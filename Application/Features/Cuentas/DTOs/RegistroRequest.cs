
using System.Text.Json.Serialization;

public record RegistroRequest(
    string Usuario,
    string Correo,
    [property: JsonPropertyName("contraseña")] string Contrasena,
    string Ciudad
);