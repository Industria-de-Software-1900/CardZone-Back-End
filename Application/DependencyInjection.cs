using System;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using Application.Features.Busqueda.Interfaces;
using Application.Features.Busqueda.Services;
using Application.Features.Explorar.Interfaces;
using Application.Features.Explorar.Services;
using Application.Features.Cards.Validators;
using Application.Features.Cuentas.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using CardZone.Application.Features.Catalogos.Interfaces;
using CardZone.Application.Features.Cuentas.Services;
using CardZone.Application.Features.Catalogos.Services;
using Application.Features.Cuentas.Services;
using Application.Features.Usuarios.Validators;
using Application.Features.Usuarios.Interfaces;
using Application.Features.Usuarios.Services;
using Application.Features.Verificacion.Interfaces;
using Application.Features.Verificacion.Services;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Catalogos.Services;
using Application.Features.Resenas.Interfaces;
using Application.Features.Resenas.Services;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Publicaciones.Services;
using Application.Features.Vendedor.Interfaces;
using Application.Features.Vendedor.Services;
using Application.Features.Alertas.Interfaces;
using Application.Features.Alertas.Services;
using Application.Features.Verificaciones.Interfaces;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Mensajes.Services;
using Application.Features.Bloqueos.Interfaces;
using Application.Features.Bloqueos.Services;
using Application.Features.Reportes.Interfaces;
using Application.Features.Reportes.Services;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Ofertas.Services;
using Application.Features.Verificaciones.Services;
using Application.Features.Deseos.Interfaces;
using Application.Features.Deseos.Services;
using Application.Features.Dispositivos.Interfaces;
using Application.Features.Dispositivos.Services;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Services;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pedidos.Interfaces;
using Application.Features.Pedidos.Services;
using Application.Common.Interfaces;
using Application.Features.Notificaciones.Manejadores;
using Core.Events;
using Application.Features.Pagos.Services;


namespace CardZone.Application;


public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegistroRequestValidator>();
        services.AddScoped<IRegistrarUsuario, RegistrarUsuario>();
        services.AddSingleton<ICatalogoCiudadesService, CatalogoCiudadesService>();
        services.AddScoped<IIniciarSesion, IniciarSesion>();
        services.AddScoped<IRefrescarToken, RefrescarToken>();
        services.AddScoped<ICerrarSesion, CerrarSesion>();
        services.AddScoped<ISolicitarRecuperacionContrasena, SolicitarRecuperacionContrasena>();
        services.AddScoped<IRestablecerContrasena, RestablecerContrasena>();
        
        services.AddScoped<IValidadorImagenPerfil, ValidadorImagenPerfil>();
        services.AddScoped<IObtenerPerfilPublico, ObtenerPerfilPublico>();
        services.AddScoped<IActualizarPerfilPropio, ActualizarPerfilPropio>();
        services.AddScoped<IActualizarFotoPerfil, ActualizarFotoPerfil>();
        services.AddScoped<IObtenerMiCuenta, ObtenerMiCuenta>();
        services.AddSingleton<IHasherCodigoVerificacion, HasherCodigoVerificacion>();
        services.AddScoped<IEstrategiaEnvioVerificacion, EstrategiaEnvioCorreo>();
        services.AddScoped<IEstrategiaEnvioVerificacion, EstrategiaEnvioTelefono>();
        services.AddScoped<IVerificationService, EnviarCodigoRegistro>();
        services.AddScoped<IVerificarContacto, VerificarContacto>();
        services.AddScoped<IObtenerCatalogosPublicacion, ObtenerCatalogosPublicacion>();
        services.AddScoped<ICrearPublicacion, CrearPublicacion>();
        services.AddScoped<ISubirFotosPublicacion, SubirFotosPublicacion>();
        services.AddScoped<IObtenedorPublicacionPropia, ObtenedorPublicacionPropia>();
        services.AddScoped<IListarMisPublicaciones, ListarMisPublicaciones>();
        services.AddScoped<IEditarPublicacion, EditarPublicacion>();
        services.AddScoped<IPausarPublicacion, PausarPublicacion>();
        services.AddScoped<IReactivarPublicacion, ReactivarPublicacion>();
        services.AddScoped<IEliminarPublicacion, EliminarPublicacion>();
        services.AddScoped<IBuscarPublicaciones, BuscarPublicaciones>();
        services.AddScoped<IObtenerExplorar, ObtenerExplorar>();
        services.AddScoped<IObtenerDetallePublicacion, ObtenerDetallePublicacion>();
        services.AddScoped<IObtenerPublicacionesSimilares, ObtenerPublicacionesSimilares>();
        services.AddScoped<ICalificarPedido, CalificarPedido>();
        services.AddScoped<IListarResenasUsuario, ListarResenasUsuario>();

        // HU-15.5: la caché de IProveedorPrecios la agrega AddInfrastructure() con un decorator.
        services.AddScoped<IProveedorPrecios, ProveedorPrecios>();
        services.AddScoped<IListarPrecios, ListarPrecios>();
        services.AddScoped<IActualizarPrecio, ActualizarPrecio>();

        // HU-05.1: crear pedido (reutilizado por la aceptación de ofertas, HU-07.2).
        services.AddScoped<ICrearPedido, CrearPedido>();

        // HU-05.2: estados del pedido (enviar, recibir, cancelar y cierre automático a los 7 días).
        services.AddScoped<IObtenedorPedido, ObtenedorPedido>();
        services.AddScoped<ICompletadorPedido, CompletadorPedido>();
        services.AddScoped<IEnviarPedido, EnviarPedido>();
        services.AddScoped<IConfirmarRecibidoPedido, ConfirmarRecibidoPedido>();
        services.AddScoped<ICancelarPedido, CancelarPedido>();
        services.AddScoped<ICompletarPedidosSinConfirmar, CompletarPedidosSinConfirmar>();

        // HU-05.3: compras y ventas del usuario.
        services.AddScoped<IListarPedidos, ListarPedidos>();

        // HU-07.2: ofertas (negociación de precio; aceptar crea el pedido con HU-05.1).
        services.AddScoped<IOperadorNegociacion, OperadorNegociacion>();
        services.AddScoped<ICrearOferta, CrearOferta>();
        services.AddScoped<IObtenerOferta, ObtenerOferta>();
        services.AddScoped<IListarOfertasConversacion, ListarOfertasConversacion>();
        services.AddScoped<IAceptarOferta, AceptarOferta>();
        services.AddScoped<IRechazarOferta, RechazarOferta>();
        services.AddScoped<IContraofertar, Contraofertar>();
        services.AddScoped<IVencerOfertas, VencerOfertas>();
        services.AddScoped<IPublicadorChatOfertas, PublicadorChatOfertas>(); // mensajes de sistema en el chat (HU-07.1)

        // HU-15.1: consultas de administración y confirmación de destacados.
        services.AddScoped<IListarUsuariosAdmin, ListarUsuariosAdmin>();
        services.AddScoped<IListarPublicacionesAdmin, ListarPublicacionesAdmin>();
        services.AddScoped<IListarPedidosAdmin, ListarPedidosAdmin>();
        services.AddScoped<IListarTransaccionesAdmin, ListarTransaccionesAdmin>();
        services.AddScoped<IListarAuditoriaAdmin, ListarAuditoriaAdmin>();
        services.AddScoped<IConfirmarTransaccionDestacado, ConfirmarTransaccionDestacado>();
        services.AddScoped<IObtenerResumenVendedor, ObtenerResumenVendedor>();

        // HU-10.1: pago por comprobante. Cambiar a pasarela = registrar otra implementación de IPagoService.
        services.AddScoped<IPagoService, PagoPorTransferenciaService>();
        services.AddScoped<IObtenedorPedidoParaPago, ObtenedorPedidoParaPago>();
        services.AddScoped<IObtenerPago, ObtenerPago>();
        services.AddScoped<ISubirComprobante, SubirComprobante>();
        services.AddScoped<IConfirmarPago, ConfirmarPago>();
        services.AddScoped<IRechazarPago, RechazarPago>();
        services.AddScoped<IAlertarPagosSinRespuesta, AlertarPagosSinRespuesta>();

        // HU-14.1: notificaciones. Los canales (IEnviadorNotificacion) los registra AddInfrastructure().
        services.AddScoped<INotificacionService, NotificacionService>();
        services.AddScoped<IListarNotificaciones, ListarNotificaciones>();
        services.AddScoped<IContarNotificacionesNoLeidas, ContarNotificacionesNoLeidas>();
        services.AddScoped<IMarcarNotificacionLeida, MarcarNotificacionLeida>();
        services.AddScoped<IMarcarTodasNotificacionesLeidas, MarcarTodasNotificacionesLeidas>();
        services.AddScoped<IObtenerPreferenciasNotificacion, ObtenerPreferenciasNotificacion>();
        services.AddScoped<IActualizarPreferenciasNotificacion, ActualizarPreferenciasNotificacion>();
        services.AddScoped<IManejadorEvento<ComprobantePagoEnviado>, NotificarComprobantePagoEnviado>();
        services.AddScoped<IManejadorEvento<PagoConfirmado>, NotificarPagoConfirmado>();
        services.AddScoped<IManejadorEvento<PagoRechazado>, NotificarPagoRechazado>();
        services.AddScoped<IManejadorEvento<ContrasenaRestablecida>, NotificarContrasenaRestablecida>();

        // HU-03.4: lista de deseos y alertas de búsqueda.
        services.AddScoped<IListarDeseos, ListarDeseos>();
        services.AddScoped<IAgregarDeseo, AgregarDeseo>();
        services.AddScoped<IQuitarDeseo, QuitarDeseo>();
        services.AddScoped<IListarAlertas, ListarAlertas>();
        services.AddScoped<ICrearAlerta, CrearAlerta>();
        services.AddScoped<ICambiarEstadoAlerta, CambiarEstadoAlerta>();
        services.AddScoped<IEliminarAlerta, EliminarAlerta>();
        services.AddScoped<IManejadorEvento<PublicacionActivada>, NotificarAlertasBusqueda>();

        // HU-04.2: verificación de artículos.
        services.AddScoped<ISolicitarVerificacion, SolicitarVerificacion>();
        services.AddScoped<IListarVerificacionesPendientes, ListarVerificacionesPendientes>();
        services.AddScoped<IObtenerDetalleVerificacion, ObtenerDetalleVerificacion>();
        services.AddScoped<IRegistrarReporteVerificacion, RegistrarReporteVerificacion>();
        services.AddScoped<IManejadorEvento<VerificacionResuelta>, NotificarVerificacionResuelta>();

        // HU-07.1: chat (el hub y la difusión en vivo están en AddInfrastructure()).
        services.AddScoped<IListarConversaciones, ListarConversaciones>();
        services.AddScoped<IObtenerConversacion, ObtenerConversacion>();
        services.AddScoped<IAbrirConversacion, AbrirConversacion>();
        services.AddScoped<IListarMensajes, ListarMensajes>();
        services.AddScoped<IMarcarConversacionLeida, MarcarConversacionLeida>();
        services.AddScoped<IRegistradorMensajes, RegistradorMensajes>();
        services.AddScoped<IEnviarMensajeTexto, EnviarMensajeTexto>();
        services.AddScoped<IEnviarMensajeFoto, EnviarMensajeFoto>();
        services.AddScoped<IManejadorEvento<MensajeEnviado>, NotificarMensajeNuevo>();

        // HU-07.3: bloqueos (las palabras de riesgo se leen en AddInfrastructure()).
        services.AddScoped<IVerificadorBloqueo, VerificadorBloqueo>();
        services.AddScoped<IListarBloqueos, ListarBloqueos>();
        services.AddScoped<IBloquearUsuario, BloquearUsuario>();
        services.AddScoped<IDesbloquearUsuario, DesbloquearUsuario>();

        // HU-08.2: reportes de estafas y contenido indebido (la cola de moderación llega en HU-15.2).
        services.AddScoped<ICrearReporte, CrearReporte>();


        // HU-14.2: dispositivos (el push es un canal más: EnviadorNotificacionPush en AddInfrastructure()).
        services.AddScoped<IGestionarDispositivos, GestionarDispositivos>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
