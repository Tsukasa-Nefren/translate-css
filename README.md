# Chat Translator Plugin

> [!WARNING]  
> **DEPRECATED**: This plugin has been deprecated and integrated into [ChatTranslatorHud-CSS](https://github.com/Tsukasa-Nefren/ChatTranslatorHud-CSS). Please use the new unified plugin instead!

A CounterStrikeSharp plugin that translates console chat messages using DeepL API.

## Features

- Automatic translation of console chat messages
- DeepL API integration (free account supported)
- Per-map translation cache (reuses previously translated content)
- Configurable via config file
- Enable/disable translation in real-time

## Installation

1. Copy the `ChatTranslator` folder to your CounterStrikeSharp plugins directory.
2. Restart the server or reload plugins.
3. The plugin will automatically create `configs/plugins/ChatTranslator/ChatTranslator.json`.
4. Open the config file and set your DeepL API key.

## Configuration

The config file is automatically generated on first load. Available settings:

```json
{
  "DeepLApiKey": "your-api-key-here",
  "TargetLanguage": "EN",
  "EnableTranslation": true,
  "CacheTranslations": true,
  "DeepLApiUrl": "https://api-free.deepl.com/v2/translate"
}
```

### Settings

- `DeepLApiKey`: Your DeepL API key (required)
- `TargetLanguage`: Target language code (default: "EN") - source language is auto-detected
- `EnableTranslation`: Enable/disable translation feature
- `CacheTranslations`: Enable/disable translation caching
- `DeepLApiUrl`: DeepL API endpoint URL

### Supported Language Codes

Use DeepL supported language codes (e.g., EN, KO, JA, ZH, DE, FR, etc.)

## Commands

- `css_translate_reload`: Reload plugin configuration
- `css_translate_toggle`: Toggle translation feature on/off

## Translation Cache

Translations are cached per map in the `translation_cache` folder. Previously translated messages are reused without API calls.

Cache files are stored as `translation_cache/{mapname}.json`.

## Building

```bash
dotnet build
```

Copy the built DLL to your CounterStrikeSharp plugins directory.
