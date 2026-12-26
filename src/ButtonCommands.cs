using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SwiftlyS2.Shared;
using SwiftlyS2.Shared.Events;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Plugins;

namespace ButtonCommandsPlugin;

[PluginMetadata(
    Id = "ButtonCommands",
    Version = "1.0.1",
    Name = "ButtonCommands",
    Author = "H-AN",
    Description = "Maps supported keys and aliases to custom player commands."
)]
public sealed class ButtonCommands : BasePlugin
{
    private const string ConfigFileName = "ButtonCommands.jsonc";
    private const string ConfigSectionName = "ButtonCommandsCFG";

    private ServiceProvider? _serviceProvider;
    private ButtonCommandsService? _service;
    private ButtonCommandsConfig _config = new();
    private ButtonCommandsBindingCatalog _bindingCatalog = ButtonCommandsBindingCatalog.Empty;
    private Guid? _aliasHookId;
    private Guid? _roundStartHookId;
    private Guid? _roundEndHookId;
    private bool _keyHookRegistered;

    public ButtonCommands(ISwiftlyCore core) : base(core)
    {
    }

    public override void Load(bool hotReload)
    {
        InitializeConfig();
        BuildRuntime();
        RegisterLifecycleHooks();
        RegisterRuntimeHooks();

        Core.Logger.LogInformation(
            "ButtonCommands loaded. Enabled={Enabled}, KeyHook={KeyHook}, AliasHook={AliasHook}, AnnouncementRoundHook={AnnouncementRoundHook}",
            _config.Enable,
            _keyHookRegistered,
            _aliasHookId.HasValue,
            _roundStartHookId.HasValue);
    }

    public override void Unload()
    {
        UnregisterRuntimeHooks();
        UnregisterLifecycleHooks();

        _service?.StopAnnouncementTimer();
        _service?.ClearAll();

        _serviceProvider?.Dispose();
        _serviceProvider = null;
        _service = null;
        _config = new ButtonCommandsConfig();
        _bindingCatalog = ButtonCommandsBindingCatalog.Empty;
    }

    private void InitializeConfig()
    {
        Core.Configuration.InitializeJsonWithModel<ButtonCommandsConfig>(ConfigFileName, ConfigSectionName).Configure(builder =>
        {
            builder.AddJsonFile(ConfigFileName, optional: false, reloadOnChange: false);
        });
    }

    private void BuildRuntime()
    {
        _serviceProvider?.Dispose();

        var services = new ServiceCollection();
        services.AddSwiftly(Core);
        services
            .AddOptionsWithValidateOnStart<ButtonCommandsConfig>()
            .BindConfiguration(ConfigSectionName);

        _serviceProvider = services.BuildServiceProvider();

        var configMonitor = _serviceProvider.GetRequiredService<IOptionsMonitor<ButtonCommandsConfig>>();
        _config = configMonitor.CurrentValue.Clone();
        _bindingCatalog = ButtonCommandsBindingCatalog.Build(_config);

        _service = new ButtonCommandsService(Core, Core.LoggerFactory.CreateLogger<ButtonCommandsService>());
        _service.UpdateConfig(_config, _bindingCatalog);
    }

    private void RegisterLifecycleHooks()
    {
        Core.Event.OnClientDisconnected += OnClientDisconnected;
        Core.Event.OnMapLoad += OnMapLoad;
        Core.Event.OnMapUnload += OnMapUnload;
    }

    private void UnregisterLifecycleHooks()
    {
        Core.Event.OnClientDisconnected -= OnClientDisconnected;
        Core.Event.OnMapLoad -= OnMapLoad;
        Core.Event.OnMapUnload -= OnMapUnload;
    }

    private void RegisterRuntimeHooks()
    {
        if (!_config.Enable)
        {
            return;
        }

        if (_bindingCatalog.NeedKeyHook)
        {
            Core.Event.OnClientKeyStateChanged += OnClientKeyStateChanged;
            _keyHookRegistered = true;
        }

        if (_bindingCatalog.NeedAliasHook)
        {
            _aliasHookId = Core.Command.HookClientCommand(OnClientCommand);
        }

        if (_config.EnableGlobalAnnouncementTimer && _bindingCatalog.NeedAnnouncementTimer)
        {
            _roundStartHookId = Core.GameEvent.HookPre<EventRoundStart>(OnRoundStart);
            _roundEndHookId = Core.GameEvent.HookPre<EventRoundEnd>(OnRoundEnd);
        }
    }

    private void UnregisterRuntimeHooks()
    {
        if (_keyHookRegistered)
        {
            Core.Event.OnClientKeyStateChanged -= OnClientKeyStateChanged;
            _keyHookRegistered = false;
        }

        if (_aliasHookId.HasValue)
        {
            Core.Command.UnhookClientCommand(_aliasHookId.Value);
            _aliasHookId = null;
        }

        if (_roundStartHookId.HasValue)
        {
            Core.GameEvent.Unhook(_roundStartHookId.Value);
            _roundStartHookId = null;
        }

        if (_roundEndHookId.HasValue)
        {
            Core.GameEvent.Unhook(_roundEndHookId.Value);
            _roundEndHookId = null;
        }
    }

    private void OnClientKeyStateChanged(IOnClientKeyStateChangedEvent @event)
    {
        _service?.HandleKeyStateChanged(@event);
    }

    private HookResult OnClientCommand(int playerId, string commandLine)
    {
        /*
        Core.Logger.LogInformation(
        $"[ButtonCommands DEBUG] Player={playerId}, Command={commandLine}");
        */

        return _service?.HandleClientCommand(playerId, commandLine) ?? HookResult.Continue;
    }

    private HookResult OnRoundStart(EventRoundStart @event)
    {
        _service?.HandleRoundStart();
        return HookResult.Continue;
    }

    private HookResult OnRoundEnd(EventRoundEnd @event)
    {
        _service?.HandleRoundEnd();
        return HookResult.Continue;
    }

    private void OnClientDisconnected(IOnClientDisconnectedEvent @event)
    {
        _service?.HandleClientDisconnected(@event.PlayerId);
    }

    private void OnMapLoad(IOnMapLoadEvent @event)
    {
        _service?.HandleMapLoad();
    }

    private void OnMapUnload(IOnMapUnloadEvent @event)
    {
        _service?.HandleMapUnload();
    }
}
