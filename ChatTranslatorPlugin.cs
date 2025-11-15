using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Config;
using CounterStrikeSharp.API.Modules.Entities;
using CounterStrikeSharp.API.Modules.Extensions;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;

namespace ChatTranslator;

[MinimumApiVersion(80)]
public class ChatTranslatorPlugin : BasePlugin, IPluginConfig<ChatTranslatorConfig>
{
    public override string ModuleName => "Chat Translator";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "Tsukasa";
    public override string ModuleDescription => "Plugin that translates console chat messages";

    public ChatTranslatorConfig Config { get; set; } = null!;
    private DeepLTranslator? _translator;
    private TranslationCache? _cache;

    public void OnConfigParsed(ChatTranslatorConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.DeepLApiKey))
        {
            Logger.LogWarning("DeepL API key is not set. Please set DeepLApiKey in config.json.");
        }

        Config = config;

        _translator = new DeepLTranslator(Logger, Config);
        _cache = new TranslationCache(Logger, Config, ModuleDirectory);
    }

    public override void Load(bool hotReload)
    {
        if (!hotReload)
        {
            _translator = new DeepLTranslator(Logger, Config);
            _cache = new TranslationCache(Logger, Config, ModuleDirectory);
        }

        RegisterListener<Listeners.OnMapStart>(OnMapStart);
        RegisterListener<Listeners.OnMapEnd>(OnMapEnd);

        AddCommandListener("say", OnSayCommand, HookMode.Pre);
        AddCommandListener("say_team", OnSayTeamCommand, HookMode.Pre);

        var currentMap = Server.MapName;
        if (!string.IsNullOrWhiteSpace(currentMap))
        {
            _cache?.SetCurrentMap(currentMap);
        }
    }

    public override void Unload(bool hotReload)
    {
        RemoveCommandListener("say", OnSayCommand, HookMode.Pre);
        RemoveCommandListener("say_team", OnSayTeamCommand, HookMode.Pre);
        _cache?.FlushCache();
        _translator?.Dispose();
    }

    private void OnMapStart(string mapName)
    {
        if (string.IsNullOrWhiteSpace(mapName))
        {
            mapName = Server.MapName;
        }
        _cache?.SetCurrentMap(mapName);
    }

    private void OnMapEnd()
    {
        _cache?.FlushCache();
    }

    private HookResult OnSayCommand(CCSPlayerController? player, CommandInfo commandInfo)
    {
        if (!Config.EnableTranslation)
        {
            return HookResult.Continue;
        }

        if (player != null && player.IsValid)
        {
            return HookResult.Continue;
        }

        var message = commandInfo.ArgString?.Trim().Trim('"') ?? "";
        if (string.IsNullOrWhiteSpace(message))
        {
            return HookResult.Continue;
        }

        if (message.StartsWith("[Translated]"))
        {
            return HookResult.Continue;
        }

        _ = ProcessAndTranslateMessage(message);
        return HookResult.Continue;
    }

    private HookResult OnSayTeamCommand(CCSPlayerController? player, CommandInfo commandInfo)
    {
        if (!Config.EnableTranslation)
        {
            return HookResult.Continue;
        }

        if (player != null && player.IsValid)
        {
            return HookResult.Continue;
        }

        var message = commandInfo.ArgString?.Trim().Trim('"') ?? "";
        if (string.IsNullOrWhiteSpace(message))
        {
            return HookResult.Continue;
        }

        if (message.StartsWith("[Translated]"))
        {
            return HookResult.Continue;
        }

        _ = ProcessAndTranslateMessage(message);
        return HookResult.Continue;
    }

    private async Task ProcessAndTranslateMessage(string originalText)
    {
        if (string.IsNullOrWhiteSpace(originalText) || originalText.StartsWith("[Translated]"))
        {
            return;
        }

        if (ShouldSkipTranslation(originalText))
        {
            return;
        }

        string? translatedText = null;
        if (_cache != null && _cache.TryGetTranslation(originalText, out translatedText) && !string.IsNullOrWhiteSpace(translatedText))
        {
            await Server.NextWorldUpdateAsync(() =>
            {
                Server.PrintToChatAll($" {ChatColors.LightRed}[Translated]{ChatColors.Green} {translatedText}");
            });
            return;
        }

        await TranslateAndUpdateMessageAsync(originalText);
    }

    private bool ShouldSkipTranslation(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var trimmed = text.Trim();
        
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return true;
        }

        if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^[\d\s\.,:;!?\-_=+*\/\\()\[\]{}|<>@#$%^&~`]+$"))
        {
            return true;
        }

        if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^[^\p{L}]+$"))
        {
            return true;
        }

        return false;
    }

    private async Task TranslateAndUpdateMessageAsync(string originalText)
    {
        try
        {
            if (_translator != null)
            {
                var result = await _translator.TranslateAsync(originalText);
                
                if (result == null)
                {
                    return;
                }
                
                if (!result.ShouldTranslate)
                {
                    return;
                }
                
                if (!string.IsNullOrWhiteSpace(result.Text))
                {
                    _cache?.SaveTranslation(originalText, result.Text);
                    
                    await Server.NextWorldUpdateAsync(() =>
                    {
                        Server.PrintToChatAll($" {ChatColors.LightRed}[Translated]{ChatColors.Green} {result.Text}");
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error occurred during translation: {Text}", originalText);
        }
    }

    [ConsoleCommand("css_translate_reload", "Reload translation plugin config")]
    public void OnReloadConfig(CCSPlayerController? player, CommandInfo commandInfo)
    {
        Config.Reload();
        OnConfigParsed(Config);
        commandInfo.ReplyToCommand("Translation plugin config reloaded.");
    }

    [ConsoleCommand("css_translate_toggle", "Toggle translation feature")]
    public void OnToggleTranslation(CCSPlayerController? player, CommandInfo commandInfo)
    {
        Config.EnableTranslation = !Config.EnableTranslation;
        Config.Update();
        var status = Config.EnableTranslation ? "enabled" : "disabled";
        commandInfo.ReplyToCommand($"Translation feature has been {status}.");
    }
}

