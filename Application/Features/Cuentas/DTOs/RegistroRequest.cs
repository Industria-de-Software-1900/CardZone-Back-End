
using System.Text.Json.Serialization;

public record RegistroRequest(
    string Usuario,
    string Correo,
    string Contrasena,
    string Ciudad,
    string? Telefono = null
);