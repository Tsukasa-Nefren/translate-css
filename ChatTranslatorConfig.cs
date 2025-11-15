using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;

namespace ChatTranslator;

public class ChatTranslatorConfig : BasePluginConfig
{
    [JsonPropertyName("DeepLApiKey")]
    public string DeepLApiKey { get; set; } = "";

    [JsonPropertyName("TargetLanguage")]
    public string TargetLanguage { get; set; } = "EN";

    [JsonPropertyName("EnableTranslation")]
    public bool EnableTranslation { get; set; } = true;

    [JsonPropertyName("CacheTranslations")]
    public bool CacheTranslations { get; set; } = true;

    [JsonPropertyName("DeepLApiUrl")]
    public string DeepLApiUrl { get; set; } = "https://api-free.deepl.com/v2/translate";
}

