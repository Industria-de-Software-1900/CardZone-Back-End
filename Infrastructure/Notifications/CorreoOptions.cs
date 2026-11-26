using System;

namespace Infrastructure.Notifications;

public class CorreoOptions
{
    public const string SectionName = "Correo";

    public string FrontendBaseUrl { get; set; } = "http://localhost:5000";
    public string RemitenteCorreo { get; set; } = "no-reply@cardzone.hn";
    public string RemitenteNombre { get; set; } = "CardZone Honduras";
    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public string? SmtpUsuario { get; set; }
    public string? SmtpContrasena { get; set; }
    public bool UsarSsl { get; set; } = true;
}
