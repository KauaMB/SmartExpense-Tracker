using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace FinancialApp.OcrService.Services;

public class ImageCompressionService : IImageCompressionService
{
    private const int MaxDimension = 1280; // Mantém o texto do cupom nítido pro OCR sem desperdício
    private const int JpegQuality = 75;

    private readonly ILogger<ImageCompressionService> _logger;

    public ImageCompressionService(ILogger<ImageCompressionService> logger)
    {
        _logger = logger;
    }

    public async Task<byte[]> CompressToJpegAsync(Stream inputStream, CancellationToken cancellationToken = default)
    {
        var originalSizeKb = inputStream.CanSeek ? inputStream.Length / 1024.0 : 0;

        using var image = await Image.LoadAsync(inputStream, cancellationToken);

        // Corrige fotos de celular que vêm "deitadas" nos metadados EXIF
        image.Mutate(x => x.AutoOrient());

        // Só redimensiona se for maior que 1280px (mantendo a proporção original)
        if (image.Width > MaxDimension || image.Height > MaxDimension)
        {
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(MaxDimension, MaxDimension),
                Mode = ResizeMode.Max
            }));
        }

        using var outputStream = new MemoryStream();
        var encoder = new JpegEncoder { Quality = JpegQuality };

        await image.SaveAsJpegAsync(outputStream, encoder, cancellationToken);
        var compressedBytes = outputStream.ToArray();

        var compressedSizeKb = compressedBytes.Length / 1024.0;
        var reduction = originalSizeKb > 0
            ? (1 - (compressedSizeKb / originalSizeKb)) * 100
            : 0;

        _logger.LogInformation(
            "Imagem comprimida: {Original:F1} KB -> {Compressed:F1} KB (redução de {Reduction:F1}%)",
            originalSizeKb,
            compressedSizeKb,
            reduction);

        return compressedBytes;
    }
}