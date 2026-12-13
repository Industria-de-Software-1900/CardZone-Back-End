using FirebaseAdmin.Messaging;
using FluentAssertions;
using Infrastructure.Notifications;

namespace CardZone.Tests.Infrastructure.Notifications;

/// <summary>HU-14.2: qué respuestas de Firebase hacen que un token se borre.</summary>
public class FirebaseServicioPushTests
{
    [Theory]
    [InlineData(MessagingErrorCode.Unregistered)]
    [InlineData(MessagingErrorCode.InvalidArgument)]
    public void EsTokenInvalido_CodigosDeTokenRechazado_EsTrue(MessagingErrorCode codigo)
    {
        FirebaseServicioPush.EsTokenInvalido(codigo).Should().BeTrue();
    }

    [Theory]
    [InlineData(MessagingErrorCode.QuotaExceeded)]
    [InlineData(MessagingErrorCode.Unavailable)]
    [InlineData(MessagingErrorCode.Internal)]
    [InlineData(MessagingErrorCode.ThirdPartyAuthError)]
    [InlineData(MessagingErrorCode.SenderIdMismatch)]
    [InlineData(null)]
    public void EsTokenInvalido_FallosPasajerosODesconocidos_ConservaElToken(MessagingErrorCode? codigo)
    {
        FirebaseServicioPush.EsTokenInvalido(codigo).Should().BeFalse();
    }
}
