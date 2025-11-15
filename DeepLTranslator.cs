using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Microsoft.Extensions.Logging;

namespace ChatTranslator;

public class TranslationResult
{
    public string? Text { get; set; }
    public bool ShouldTranslate { get; set; }
}

public class DeepLTranslator : IDisposable
{
    private readonly ILogger _logger;
    private readonly ChatTranslatorConfig _config;
    private readonly HttpClient _httpClient;

    public DeepLTranslator(ILogger logger, ChatTranslatorConfig config)
    {
        _logger = logger;
        _config = config;
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(5);
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }

    public async Task<TranslationResult?> TranslateAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogWarning("Translation text is null or empty");
            return null;
        }

        if (string.IsNullOrWhiteSpace(_config.DeepLApiKey))
        {
            _logger.LogWarning("DeepL API key is not set");
            return null;
        }

        try
        {
            var requestBody = new Dictionary<string, object>
            {
                { "text", new[] { text } },
                { "target_lang", _config.TargetLanguage }
            };

            var json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, _config.DeepLApiUrl)
            {
                Content = content
            };

            request.Headers.Add("Authorization", $"DeepL-Auth-Key {_config.DeepLApiKey}");

            var response = await _httpClient.SendAsync(request);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("DeepL API request failed: {StatusCode} - {Content}", response.StatusCode, errorContent);
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<DeepLResponse>(responseContent);

            if (result?.translations != null && result.translations.Length > 0)
            {
                var translation = result.translations[0];
                var detectedLanguage = translation.detected_source_language?.ToUpperInvariant();
                var targetLanguage = _config.TargetLanguage.ToUpperInvariant();
                
                if (detectedLanguage == targetLanguage)
                {
                    return new TranslationResult { Text = null, ShouldTranslate = false };
                }
                
                return new TranslationResult { Text = translation.text, ShouldTranslate = true };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during translation: {Text}", text);
            return null;
        }
    }
    
    private class DeepLResponse
    {
        public DeepLTranslation[]? translations { get; set; }
    }

    private class DeepLTranslation
    {
        public string? text { get; set; }
        public string? detected_source_language { get; set; }
    }
}

