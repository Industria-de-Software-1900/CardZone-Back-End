using System;
using Core.Enums;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string NombreUsuario { get; set; } = string.Empty;
    public string Ciudad { get; set; } = string.Empty;
    public DateTimeOffset FechaRegistro { get; set; } = DateTimeOffset.UtcNow;
    public PlanUsuario Plan { get; set; } = PlanUsuario.Gratis;
    public bool CorreoVerificado { get; set; }
    public bool TelefonoVerificado { get; set; }
    public string? FotoUrl { get; set; }
    public string? Descripcion { get; set; }
    public decimal? PromedioVendedor { get; set; }
    public decimal? PromedioComprador { get; set; }
    public int VentasCompletadas { get; set; }
    public bool IdentidadVerificada { get; set; }
}
