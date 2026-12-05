using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace FinancialApp.OcrService.Services;

public class GeminiOcrService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IImageCompressionService _imageCompressionService;
    private readonly string _apiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash:generateContent";

    public GeminiOcrService(
        HttpClient httpClient,
        IConfiguration configuration,
        IImageCompressionService imageCompressionService)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _imageCompressionService = imageCompressionService;
    }

    public async Task<string> ProcessReceiptImageAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["Gemini:ApiKey"];

        if (string.IsNullOrEmpty(apiKey))
        {
            throw new Exception("Gemini API Key is missing from configuration.");
        }

        await using var inputStream = file.OpenReadStream();
        var compressedBytes = await _imageCompressionService.CompressToJpegAsync(inputStream, cancellationToken);
        var base64Image = Convert.ToBase64String(compressedBytes);

        var prompt = @"Analyze this receipt image. 
               Extract the total value (as a number), the merchant name (as text), and the date (YYYY-MM-DD). 
               Also, extract every single product line by line and classify each one into a logical Category (e.g., Alimentação, Limpeza, Higiene, etc.).
               Return ONLY a valid JSON object exactly like this, without Markdown formatting: 
               { 
                 ""MerchantName"": ""Name"", 
                 ""TotalValue"": 0.00, 
                 ""Date"": ""YYYY-MM-DD"",
                 ""Items"": [
                   { ""Name"": ""Product Name"", ""Category"": ""Limpeza"", ""Price"": 1.50 }
                 ]
               }";

        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new object[] {
                        new { text = prompt },
                        new { inline_data = new { mime_type = "image/jpeg", data = base64Image } }
                }}
            }
        };

        var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{_apiUrl}?key={apiKey}", jsonContent, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new Exception($"Gemini API Error: {error}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        using var document = JsonDocument.Parse(responseJson);
        var extractedText = document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return extractedText ?? throw new Exception("Gemini returned an empty response.");
    }
}