using Microsoft.Extensions.Logging;
using SwiftlyS2.Shared;
using SwiftlyS2.Shared.Events;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Players;

namespace ButtonCommandsPlugin;

internal sealed class ButtonCommandsService
{
    private const float ImmediateDuplicateWindowSeconds = 0.01f;
    private const int MaxMenusToClosePerPress = 16;
    private const float AnnouncementTimerTickSeconds = 1.0f;

    private readonly ISwiftlyCore _core;
    private readonly ILogger<ButtonCommandsService> _logger;
    private readonly Dictionary<ulong, ButtonCommandsRuntimeState> _statesBySessionId = [];
    private readonly Dictionary<int, ulong> _sessionIdByPlayerId = [];

    private ButtonCommandsConfig _config = new();
    private ButtonCommandsBindingCatalog _bindingCatalog = ButtonCommandsBindingCatalog.Empty;
    private CancellationTokenSource? _announcementTimer;
    private float _nextAnnouncementAt;

    public ButtonCommandsService(ISwiftlyCore core, ILogger<ButtonCommandsService> logger)
    {
        _core = core;
        _logger = logger;
    }

    public void UpdateConfig(ButtonCommandsConfig config, ButtonCommandsBindingCatalog bindingCatalog)
    {
        _config = config.Clone();
        _bindingCatalog = bindingCatalog;
        ResetAnnouncementSchedule();

        if (!_config.Enable)
        {
            ClearAll();
            StopAnnouncementTimer();
        }
    }

    public void HandleKeyStateChanged(IOnClientKeyStateChangedEvent @event)
    {
        if (!_config.Enable || !_bindingCatalog.NeedKeyHook)
        {
            return;
        }

        if (_bindingCatalog.CtrlClosesMenus
            && @event.Pressed
            && @event.Key == KeyKind.Ctrl)
        {
            var menuPlayer = _core.PlayerManager.GetPlayer(@event.PlayerId);
            CloseMenusForPlayer(menuPlayer);
            return;
        }

        if (_config.TriggerOnlyOnPressed && !@event.Pressed)
        {
            return;
        }

        if (!_bindingCatalog.TryGetKeyBinding(@event.Key.ToString(), out var binding))
        {
            return;
        }

        var player = _core.PlayerManager.GetPlayer(@event.PlayerId);
        if (!CanUseBinding(player, binding))
        {
            return;
        }

        if (HasOpenMenu(player))
        {
            return;
        }

        _ = TryExecuteMappedCommand(player, binding.BindingKey, binding.Command, null);
    }

    public HookResult HandleClientCommand(int playerId, string commandLine)
    {
        if (!_config.Enable || !_bindingCatalog.NeedAliasHook)
        {
            return HookResult.Continue;
        }

        if (!_bindingCatalog.TryGetAliasBinding(commandLine, out var binding))
        {
            return HookResult.Continue;
        }

        var player = _core.PlayerManager.GetPlayer(playerId);
        if (!CanUseBinding(player, binding))
        {
            return HookResult.Stop;
        }

        // Once an alias-backed binding is configured, never fall back to the native
        // autobuy/rebuy behavior, even if we skip the mapped shortcut while a menu is open.
        if (HasOpenMenu(player))
        {
            return HookResult.Stop;
        }

        _ = TryExecuteMappedCommand(player, binding.BindingKey, binding.Command, null);
        return HookResult.Stop;
    }

    public void HandleClientDisconnected(int playerId)
    {
        if (!_sessionIdByPlayerId.Remove(playerId, out var sessionId))
        {
            return;
        }

        _statesBySessionId.Remove(sessionId);
    }

    public void HandleMapLoad()
    {
        ClearAll();
        StopAnnouncementTimer();
    }

    public void HandleMapUnload()
    {
        ClearAll();
        StopAnnouncementTimer();
    }

    public void HandleRoundStart()
    {
        RestartAnnouncementTimer();
    }

    public void HandleRoundEnd()
    {
        StopAnnouncementTimer();
    }

    public void ClearAll()
    {
        _statesBySessionId.Clear();
        _sessionIdByPlayerId.Clear();
    }

    public void StopAnnouncementTimer()
    {
        if (_announcementTimer is not null)
        {
            _announcementTimer.Cancel();
            _announcementTimer.Dispose();
            _announcementTimer = null;
        }

        ResetAnnouncementSchedule();
    }

    private void RestartAnnouncementTimer()
    {
        StopAnnouncementTimer();

        if (!_config.Enable
            || !_config.EnableGlobalAnnouncementTimer
            || !_bindingCatalog.NeedAnnouncementTimer)
        {
            return;
        }

        _announcementTimer = _core.Scheduler.RepeatBySeconds(AnnouncementTimerTickSeconds, OnAnnouncementTimerTick);
        _core.Scheduler.StopOnMapChange(_announcementTimer);
    }

    private void OnAnnouncementTimerTick()
    {
        if (!_config.Enable
            || !_config.EnableGlobalAnnouncementTimer
            || !_bindingCatalog.NeedAnnouncementTimer)
        {
            return;
        }

        var currentTime = _core.Engine.GlobalVars.CurrentTime;
        if (_nextAnnouncementAt <= 0.0f)
        {
            _nextAnnouncementAt = currentTime + GetAnnouncementIntervalSeconds();
            return;
        }

        if (currentTime < _nextAnnouncementAt)
        {
            return;
        }

        var eligiblePlayers = GetEligibleAnnouncementPlayers();
        if (eligiblePlayers.Count == 0)
        {
            _nextAnnouncementAt = currentTime + GetAnnouncementIntervalSeconds();
            return;
        }

        foreach (var connectedPlayer in eligiblePlayers)
        {
            var announcement = ChooseRandomAnnouncementForPlayer(connectedPlayer);
            if (announcement is null)
            {
                continue;
            }

            var translationKey = GetAnnouncementTranslationKey(announcement.Value.BindingKey);
            var buttonLabel = GetBindingDisplayName(announcement.Value.BindingKey);
            var commandDisplay = GetCommandDisplay(announcement.Value.Command);
            var localizer = _core.Translation.GetPlayerLocalizer(connectedPlayer);
            var message = localizer[translationKey, buttonLabel, commandDisplay];
            if (string.IsNullOrWhiteSpace(message))
            {
                continue;
            }

            connectedPlayer.SendMessage(MessageType.Chat, message);
        }

        _nextAnnouncementAt = currentTime + GetAnnouncementIntervalSeconds();
    }

    private List<IPlayer> GetEligibleAnnouncementPlayers()
    {
        var players = new List<IPlayer>();

        foreach (var player in _core.PlayerManager.GetAllPlayers())
        {
            if (TryGetConnectedPlayer(player, out var connectedPlayer))
            {
                players.Add(connectedPlayer);
            }
        }

        return players;
    }

    private bool TryExecuteMappedCommand(
        IPlayer? player,
        string bindingKey,
        string command,
        int? clientTick)
    {
        if (!TryGetConnectedPlayer(player, out var connectedPlayer))
        {
            return false;
        }

        var state = GetOrCreateState(connectedPlayer);
        var currentTime = _core.Engine.GlobalVars.CurrentTime;
        if (!CanTrigger(state, bindingKey, command, currentTime, clientTick))
        {
            return false;
        }

        try
        {
            connectedPlayer.ExecuteCommand(command);
            UpdateTriggerState(state, bindingKey, command, currentTime, clientTick);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to execute mapped command '{Command}' for player {PlayerId} via binding '{BindingKey}'.",
                command,
                connectedPlayer.PlayerID,
                bindingKey);
            return false;
        }
    }

    private bool CanTrigger(
        ButtonCommandsRuntimeState state,
        string bindingKey,
        string command,
        float currentTime,
        int? clientTick)
    {
        var cooldownSeconds = Math.Max(0, _config.PerBindingCooldownMs) / 1000.0f;
        if (cooldownSeconds > 0.0f
            && state.LastTriggeredAtByBinding.TryGetValue(bindingKey, out var lastTriggeredAt)
            && currentTime - lastTriggeredAt < cooldownSeconds)
        {
            return false;
        }

        if (clientTick.HasValue
            && state.LastTriggeredClientTickByBinding.TryGetValue(bindingKey, out var lastClientTick)
            && lastClientTick == clientTick.Value)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(state.LastDispatchedCommand)
            && string.Equals(state.LastDispatchedCommand, command, StringComparison.OrdinalIgnoreCase)
            && currentTime - state.LastDispatchedAt < ImmediateDuplicateWindowSeconds)
        {
            return false;
        }

        return true;
    }

    private static void UpdateTriggerState(
        ButtonCommandsRuntimeState state,
        string bindingKey,
        string command,
        float currentTime,
        int? clientTick)
    {
        state.LastTriggeredAtByBinding[bindingKey] = currentTime;
        if (clientTick.HasValue)
        {
            state.LastTriggeredClientTickByBinding[bindingKey] = clientTick.Value;
        }

        state.LastDispatchedCommand = command;
        state.LastDispatchedAt = currentTime;
    }

    private ButtonCommandsRuntimeState GetOrCreateState(IPlayer player)
    {
        var sessionId = player.SessionId;
        if (_sessionIdByPlayerId.TryGetValue(player.PlayerID, out var existingSessionId) && existingSessionId != sessionId)
        {
            _statesBySessionId.Remove(existingSessionId);
        }

        if (_statesBySessionId.TryGetValue(sessionId, out var existingState))
        {
            existingState.PlayerId = player.PlayerID;
            _sessionIdByPlayerId[player.PlayerID] = sessionId;
            return existingState;
        }

        var state = new ButtonCommandsRuntimeState
        {
            SessionId = sessionId,
            PlayerId = player.PlayerID
        };

        _statesBySessionId[sessionId] = state;
        _sessionIdByPlayerId[player.PlayerID] = sessionId;
        return state;
    }

    private bool TryGetConnectedPlayer(IPlayer? player, out IPlayer connectedPlayer)
    {
        connectedPlayer = null!;

        if (player is null || !player.IsValid || player.PlayerID < 0)
        {
            return false;
        }

        if (!_config.AllowBots && player.IsFakeClient)
        {
            return false;
        }

        if (player.Controller is null || !player.Controller.IsValid)
        {
            return false;
        }

        connectedPlayer = player;
        return true;
    }

    private void CloseMenusForPlayer(IPlayer? player)
    {
        if (!TryGetConnectedPlayer(player, out var connectedPlayer))
        {
            return;
        }

        try
        {
            // Closing a child may synchronously reopen its parent in either menu system.
            for (var depth = 0; depth < MaxMenusToClosePerPress; depth++)
            {
                var session = _core.Menu.GetSession(connectedPlayer);
                if (session is { IsOpen: true })
                {
                    session.Close();
                    continue;
                }

                if (!HasClassicMenu(connectedPlayer))
                    break;

#pragma warning disable CS0618 // ShopCore still opens classic menus.
                _core.MenusAPI.CloseActiveMenu(connectedPlayer);
#pragma warning restore CS0618
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to close menus for player {PlayerId} through the reserved menu-close binding.",
                connectedPlayer.PlayerID);
        }
    }

    private bool HasClassicMenu(IPlayer player)
    {
#pragma warning disable CS0618 // Classic menus are tracked separately from Core.Menu.
        return _core.MenusAPI.GetCurrentMenu(player) is not null;
#pragma warning restore CS0618
    }

    private bool HasOpenMenu(IPlayer? player)
    {
        if (!TryGetConnectedPlayer(player, out var connectedPlayer))
        {
            return false;
        }

        try
        {
            var session = _core.Menu.GetSession(connectedPlayer);

            return session is { IsOpen: true } || HasClassicMenu(connectedPlayer);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to query current menu for player {PlayerId} while checking whether mapped bindings should be suppressed.",
                connectedPlayer.PlayerID);

            return false;
        }
    }

    private bool CanUseBinding(IPlayer? player, ButtonCommandsBindingCatalog.ConfiguredBinding binding)
    {
        if (!TryGetConnectedPlayer(player, out var connectedPlayer))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(binding.AdminFlag))
        {
            return true;
        }

#if false
        var requiredFlags = binding.AdminFlag
            .Split([',', '，'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (requiredFlags.Length == 0)
        {
            return true;
        }

#endif

        var requiredFlags = binding.AdminFlag
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (requiredFlags.Length == 0)
        {
            return true;
        }

        foreach (var requiredFlag in requiredFlags)
        {
            if (_core.Permission.PlayerHasPermission(connectedPlayer.SteamID, requiredFlag))
            {
                return true;
            }
        }

        return false;
    }

    private ButtonCommandsBindingCatalog.ConfiguredBinding? ChooseRandomAnnouncementForPlayer(IPlayer player)
    {
        var candidates = _bindingCatalog.AnnouncementBindings
            .Where(binding => CanUseBinding(player, binding))
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        var state = GetOrCreateState(player);
        if (candidates.Count == 1)
        {
            state.LastAnnouncementBindingKey = candidates[0].BindingKey;
            return candidates[0];
        }

        var availableCandidates = candidates.ToList();
        if (!string.IsNullOrWhiteSpace(state.LastAnnouncementBindingKey))
        {
            var filteredCandidates = availableCandidates
                .Where(binding => !binding.BindingKey.Equals(state.LastAnnouncementBindingKey, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (filteredCandidates.Count > 0)
            {
                availableCandidates = filteredCandidates;
            }
        }

        var selected = availableCandidates[Random.Shared.Next(availableCandidates.Count)];
        state.LastAnnouncementBindingKey = selected.BindingKey;
        return selected;
    }

    private static string GetAnnouncementTranslationKey(string bindingKey)
    {
        return $"buttoncommands.announcement.{bindingKey}";
    }

    private static string GetBindingDisplayName(string bindingKey)
    {
        return bindingKey switch
        {
            "ButtonE" => "E",
            "ButtonR" => "R",
            "ButtonShift" => "Shift",
            "ButtonTab" => "Tab",
            "ButtonF" => "F",
            "ButtonF3" => "F3",
            "ButtonF4" => "F4",
            _ => bindingKey
        };
    }

    private static string GetCommandDisplay(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return string.Empty;
        }

        var normalized = command.Trim();
        if (normalized.StartsWith("sw_", StringComparison.OrdinalIgnoreCase) && !normalized.Contains(' '))
        {
            return $"!{normalized[3..]}";
        }

        return normalized;
    }

    private float GetAnnouncementIntervalSeconds()
    {
        return Math.Max(1.0f, _config.GlobalAnnouncementIntervalSeconds);
    }

    private void ResetAnnouncementSchedule()
    {
        _nextAnnouncementAt = 0.0f;
    }
}
