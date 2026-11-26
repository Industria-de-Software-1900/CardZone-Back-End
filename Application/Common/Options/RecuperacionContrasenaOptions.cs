using System;

namespace Application.Common.Options;

public class RecuperacionContrasenaOptions
{
    public const string SectionName = "Correo";

    public string FrontendBaseUrl { get; set; } = "http://localhost:5000";
}
