using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using RotomMark.Windows;

namespace RotomMark;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/rmark";

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ICommandManager _commandManager;
    private readonly Configuration _config;
    private readonly WindowSystem _windowSystem = new("RotomMark");
    private readonly ConfigWindow _configWindow;
    private readonly MarkerOverlay _markerOverlay;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        IClientState clientState,
        ICommandManager commandManager,
        ICondition condition,
        IGameGui gameGui,
        IObjectTable objectTable,
        ITextureProvider textureProvider)
    {
        _pluginInterface = pluginInterface;
        _commandManager = commandManager;

        _config = _pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        _config.Initialize(_pluginInterface);

        _markerOverlay = new MarkerOverlay(_config, clientState, condition, gameGui, objectTable, textureProvider);
        _configWindow = new ConfigWindow(_config, _markerOverlay, textureProvider);

        _windowSystem.AddWindow(_markerOverlay);
        _windowSystem.AddWindow(_configWindow);

        _commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open RotomMark settings. Use '/rmark toggle' to toggle markers.",
        });

        _pluginInterface.UiBuilder.Draw += _windowSystem.Draw;
        _pluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        _pluginInterface.UiBuilder.OpenMainUi += ToggleConfigUi;
    }

    private void OnCommand(string command, string args)
    {
        if (args.Trim().Equals("toggle", StringComparison.OrdinalIgnoreCase))
        {
            _config.Enabled = !_config.Enabled;
            _config.Save();
            return;
        }

        ToggleConfigUi();
    }

    private void ToggleConfigUi() => _configWindow.Toggle();

    public void Dispose()
    {
        _pluginInterface.UiBuilder.Draw -= _windowSystem.Draw;
        _pluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        _pluginInterface.UiBuilder.OpenMainUi -= ToggleConfigUi;

        _commandManager.RemoveHandler(CommandName);
        _windowSystem.RemoveAllWindows();
    }
}
