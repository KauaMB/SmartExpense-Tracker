namespace FinancialApp.OcrService.Services;

public interface IImageCompressionService
{
    Task<byte[]> CompressToJpegAsync(Stream inputStream, CancellationToken cancellationToken = default);
}