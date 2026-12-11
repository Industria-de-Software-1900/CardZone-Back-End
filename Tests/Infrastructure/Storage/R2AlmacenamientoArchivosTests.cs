using Amazon.S3;
using Amazon.S3.Model;
using FluentAssertions;
using Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace CardZone.Tests.Infrastructure.Storage;

/// <summary>CA7: subida a R2 con clave perfiles/{usuarioId}/{guid}.{ext} y borrado solo de URLs de nuestro bucket.</summary>
public class R2AlmacenamientoArchivosTests
{
    private const string BaseUrl = "https://media.cardzone.hn";
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000060");

    private readonly Mock<IAmazonS3> _s3Mock = new();
    private readonly R2AlmacenamientoArchivos _almacenamiento;
    private PutObjectRequest? _subida;

    public R2AlmacenamientoArchivosTests()
    {
        _s3Mock.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PutObjectRequest, CancellationToken>((r, _) => _subida = r)
            .ReturnsAsync(new PutObjectResponse());
        _s3Mock.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteObjectResponse());

        var options = Options.Create(new R2Options
        {
            AccountId = "cuenta",
            AccessKeyId = "id",
            SecretAccessKey = "secreto",
            Bucket = "cardzone-media",
            PublicBaseUrl = BaseUrl + "/"
        });
        _almacenamiento = new R2AlmacenamientoArchivos(_s3Mock.Object, options, NullLogger<R2AlmacenamientoArchivos>.Instance);
    }

    private PutObjectRequest Subida() => _subida ?? throw new Xunit.Sdk.XunitException("No se llamó a PutObjectAsync.");

    [Fact]
    public async Task SubirArchivoAsync_FotoDePerfil_UsaClavePerfilesUsuarioGuidYDevuelveUrlPublica()
    {
        await using var contenido = new MemoryStream([1, 2, 3]);

        var url = await _almacenamiento.SubirArchivoAsync(contenido, "Mi Foto.PNG", "image/png", $"/perfiles/{UsuarioId}/");

        var subida = Subida();
        subida.BucketName.Should().Be("cardzone-media");
        subida.Key.Should().MatchRegex($"^perfiles/{UsuarioId}/[0-9a-f]{{32}}\\.png$");
        subida.ContentType.Should().Be("image/png");
        subida.DisablePayloadSigning.Should().BeTrue();
        subida.InputStream.Should().BeSameAs(contenido);
        url.Should().Be($"{BaseUrl}/{subida.Key}");
    }

    [Fact]
    public async Task SubirArchivoAsync_DosVeces_GeneraClavesDistintas()
    {
        var primera = await _almacenamiento.SubirArchivoAsync(new MemoryStream([1]), "a.jpg", "image/jpeg", "perfiles/x");
        var segunda = await _almacenamiento.SubirArchivoAsync(new MemoryStream([1]), "a.jpg", "image/jpeg", "perfiles/x");

        primera.Should().NotBe(segunda);
    }

    [Fact]
    public async Task EliminarArchivoAsync_UrlDeNuestroBucket_BorraEsaClave()
    {
        var clave = $"perfiles/{UsuarioId}/0123456789abcdef0123456789abcdef.webp";

        await _almacenamiento.EliminarArchivoAsync($"{BaseUrl}/{clave}");

        _s3Mock.Verify(s => s.DeleteObjectAsync(
            It.Is<DeleteObjectRequest>(r => r.BucketName == "cardzone-media" && r.Key == clave),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("https://placehold.co/200x200/png")]                                     // externa (seed)
    [InlineData("http://localhost:5075/uploads/perfiles/vieja.jpg")]                     // proveedor Local anterior
    [InlineData("https://media.cardzone.hn.evil.com/perfiles/x.jpg")]                     // dominio que solo empieza igual
    [InlineData("https://media.cardzone.hn/perfiles/../secreto.txt")]                     // path traversal
    [InlineData("https://media.cardzone.hn/")]                                            // sin clave
    [InlineData("https://media.cardzone.hn/perfiles/x.jpg?v=2")]                          // query
    [InlineData("")]
    public async Task EliminarArchivoAsync_UrlAjenaOSospechosa_NoBorraNada(string url)
    {
        await _almacenamiento.EliminarArchivoAsync(url);

        _s3Mock.Verify(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EliminarArchivoAsync_FallaR2_NoPropagaLaExcepcion()
    {
        _s3Mock.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("R2 no disponible"));

        var accion = () => _almacenamiento.EliminarArchivoAsync($"{BaseUrl}/perfiles/x/abc.jpg");

        await accion.Should().NotThrowAsync();
    }
}
