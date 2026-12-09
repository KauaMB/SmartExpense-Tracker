using System.Text;
using FinancialApp.OcrService.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;

namespace FinancialApp.OcrService.UnitTests;

public class ImageCompressionServiceTests
{
    private readonly ImageCompressionService _sut;

    public ImageCompressionServiceTests()
    {
        var logger = Substitute.For<ILogger<ImageCompressionService>>();
        _sut = new ImageCompressionService(logger);
    }

    private static async Task<MemoryStream> CreatePngStreamAsync(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height);
        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0; // Rebobina a "fita" para o início antes do serviço ler
        return stream;
    }

    [Fact]
    public async Task CompressToJpegAsync_WhenImageExceedsMaxDimension_ShouldResizeProportionallyAndConvertToJpeg()
    {
        // Arrange: PNG grande de 2500x1500 (proporção 5:3)
        await using var inputStream = await CreatePngStreamAsync(2500, 1500);

        // Act
        var compressedBytes = await _sut.CompressToJpegAsync(inputStream);

        // Assert
        Assert.NotEmpty(compressedBytes);

        var info = Image.Identify(compressedBytes);

        Assert.Equal(JpegFormat.Instance, info.Metadata.DecodedImageFormat);
        Assert.Equal(1280, info.Width);
        Assert.Equal(768, info.Height); // 1500 * (1280 / 2500) = 768 mantendo a proporção
    }

    [Fact]
    public async Task CompressToJpegAsync_WhenImageIsSmallerThanMaxDimension_ShouldKeepDimensionsAndConvertToJpeg()
    {
        // Arrange: PNG pequeno de 800x600 (não deve ser esticado)
        await using var inputStream = await CreatePngStreamAsync(800, 600);

        // Act
        var compressedBytes = await _sut.CompressToJpegAsync(inputStream);

        // Assert
        var info = Image.Identify(compressedBytes);

        Assert.Equal(JpegFormat.Instance, info.Metadata.DecodedImageFormat);
        Assert.Equal(800, info.Width);
        Assert.Equal(600, info.Height);
    }

    [Fact]
    public async Task CompressToJpegAsync_WhenStreamIsNotAValidImage_ShouldThrowUnknownImageFormatException()
    {
        // Arrange: arquivo de texto disfarçado de imagem
        var fakeBytes = Encoding.UTF8.GetBytes("isso aqui definitivamente nao e um cupom fiscal");
        await using var invalidStream = new MemoryStream(fakeBytes);

        // Act & Assert
        await Assert.ThrowsAsync<UnknownImageFormatException>(
            () => _sut.CompressToJpegAsync(invalidStream));
    }
}