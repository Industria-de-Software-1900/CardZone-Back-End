using System.Reflection;
using API.Authorization;
using CardZone.API.Controllers.Admin;
using CardZone.API.Filters;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace CardZone.Tests.API.Controllers;

/// <summary>
/// HU-15.1: reglas de /api/v1/admin que se rompen fácil al agregar un endpoint: todo controlador admin
/// exige SoloAdmin y toda acción que cambia algo lleva [Auditar].
/// </summary>
public class ControladoresAdminTests
{
    private static readonly Type[] Controladores = typeof(ControladorAdminBase).Assembly.GetTypes()
        .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
        .ToArray();

    private static IEnumerable<Type> ControladoresAdmin =>
        Controladores.Where(t => t.Namespace == typeof(ControladorAdminBase).Namespace);

    [Fact]
    public void ControladoresAdmin_HeredanLaBaseConPoliticaSoloAdmin()
    {
        // Assert
        typeof(ControladorAdminBase).GetCustomAttribute<AuthorizeAttribute>()!.Policy.Should().Be(PoliticasAutorizacion.SoloAdmin);
        ControladoresAdmin.Should().NotBeEmpty()
            .And.OnlyContain(t => t.IsSubclassOf(typeof(ControladorAdminBase)));
        ControladoresAdmin.Should().OnlyContain(t => t.GetCustomAttribute<AllowAnonymousAttribute>(true) == null);
    }

    [Fact]
    public void RutasAdmin_SoloEnControladoresAdmin()
    {
        // Act
        var fuera = Controladores
            .Where(t => t.Namespace != typeof(ControladorAdminBase).Namespace)
            .Where(t => t.GetCustomAttribute<RouteAttribute>()?.Template.StartsWith("api/v1/admin") == true)
            .Select(t => t.Name);

        // Assert
        fuera.Should().BeEmpty();
    }

    [Fact]
    public void AccionesQueCambianDatos_LlevanAuditar()
    {
        // Act
        var sinAuditar = ControladoresAdmin
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>()
                .SelectMany(a => a.HttpMethods)
                .Any(FiltroAccionesAuditadas.EsCambio))
            .Where(m => m.GetCustomAttribute<AuditarAttribute>() is null)
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}");

        // Assert
        sinAuditar.Should().BeEmpty();
    }
}
