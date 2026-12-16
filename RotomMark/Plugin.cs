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
    private readonly IPluginLog _log;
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
        IPluginLog pluginLog,
        ITextureProvider textureProvider)
    {
        _pluginInterface = pluginInterface;
        _commandManager = commandManager;
        _log = pluginLog;

        _config = _pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        _config.Initialize(_pluginInterface);

        _markerOverlay = new MarkerOverlay(_config, clientState, condition, gameGui, objectTable, pluginLog, textureProvider);
        _configWindow = new ConfigWindow(_config, _markerOverlay, textureProvider);

        _windowSystem.AddWindow(_markerOverlay);
        _windowSystem.AddWindow(_configWindow);

        _commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open RotomMark settings. Subcommands: 'toggle', 'debug'.",
        });

        _pluginInterface.UiBuilder.Draw += _windowSystem.Draw;
        _pluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        _pluginInterface.UiBuilder.OpenMainUi += ToggleConfigUi;

        _log.Information(
            "RotomMark loaded (Enabled={Enabled}, Enemies={Enemies}, Friendlies={Friendlies}, Jobs=[{Jobs}], DebugLog={DebugLog})",
            _config.Enabled,
            _config.ShowOnEnemies,
            _config.ShowOnFriendlies,
            string.Join(",", _config.EnabledJobs),
            _config.DebugLog);
    }

    private void OnCommand(string command, string args)
    {
        var arg = args.Trim().ToLowerInvariant();
        switch (arg)
        {
            case "toggle":
                _config.Enabled = !_config.Enabled;
                _config.Save();
                _log.Information("RotomMark toggled: Enabled={Enabled}", _config.Enabled);
                break;
            case "debug":
                _config.DebugLog = !_config.DebugLog;
                _config.Save();
                _log.Information("RotomMark debug logging: {DebugLog}", _config.DebugLog);
                break;
            default:
                ToggleConfigUi();
                break;
        }
    }

    private void ToggleConfigUi() => _configWindow.Toggle();

    public void Dispose()
    {
        _pluginInterface.UiBuilder.Draw -= _windowSystem.Draw;
        _pluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        _pluginInterface.UiBuilder.OpenMainUi -= ToggleConfigUi;

        _commandManager.RemoveHandler(CommandName);
        _windowSystem.RemoveAllWindows();
        _log.Information("RotomMark unloaded.");
    }
}
