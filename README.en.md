# ButtonCommands

<div align="center">
  <a href="./README.en.md"><img src="https://flagcdn.com/48x36/gb.png" alt="English" width="48" height="36" /> <strong>English</strong></a>
  &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
  <a href="./README.md"><img src="https://flagcdn.com/48x36/cn.png" alt="中文" width="48" height="36" /> <strong>中文版</strong></a>
</div>

<hr>

`ButtonCommands` maps a small fixed set of CS2-friendly inputs to custom command strings executed as the triggering player.

This version only keeps the mappings you confirmed are useful:

- Direct keys: `ButtonE`, `ButtonR`, `ButtonShift`, `ButtonTab`, `ButtonF`
- F-key alias mappings: `ButtonF3`, `ButtonF4`
- Reserved menu-close toggle: `UseCtrlCloseAllMenus`

Each mapping is a group object with its own `Enable` switch. Disabled groups are not added to the runtime catalog and are not hooked.

## Layout

- `src/ButtonCommands.csproj`
- `src/ButtonCommands.cs`
- `src/ButtonCommands.Config.cs`
- `src/ButtonCommands.BindingCatalog.cs`
- `src/ButtonCommands.Service.cs`
- `src/ButtonCommands.RuntimeState.cs`
- `configs/plugins/ButtonCommands/ButtonCommands.jsonc`
- `resources/translations/zh-CN.jsonc`
- `resources/translations/en.jsonc`

## Example Configuration

```jsonc
{
  "ButtonCommandsCFG": {
    "Enable": true,
    "AllowBots": false,
    "TriggerOnlyOnPressed": true,
    "PerBindingCooldownMs": 120,
    "EnableGlobalAnnouncementTimer": true,
    "GlobalAnnouncementIntervalSeconds": 90,
    "UseCtrlCloseAllMenus": true,
    "ButtonE": {
      "Enable": true,
      "Command": "sw_shop",
      "AdminFlag": "",
      "EnableMessage": false
    },
    "ButtonR": {
      "Enable": true,
      "Command": "sw_shop",
      "AdminFlag": "",
      "EnableMessage": false
    },
    "ButtonShift": {
      "Enable": true,
      "Command": "sw_shop",
      "AdminFlag": "",
      "EnableMessage": false
    },
    "ButtonTab": {
      "Enable": true,
      "Command": "sw_zmenu",
      "AdminFlag": "admin.menu,admin.*",
      "EnableMessage": false
    },
    "ButtonF": {
      "Enable": true,
      "Command": "sw_shop",
      "AdminFlag": "",
      "EnableMessage": false
    },
    "ButtonF3": {
      "Enable": true,
      "Command": "sw_zclass",
      "AdminFlag": "",
      "EnableMessage": true
    },
    "ButtonF4": {
      "Enable": true,
      "Command": "sw_zmenu",
      "AdminFlag": "",
      "EnableMessage": true
    }
  }
}
```

## Mapping Fields

- `Enable`: whether this binding group is active
- `Command`: the command executed as the triggering player
- `AdminFlag`: leave empty to allow everyone, or fill one or more SwiftlyS2 permission strings separated by `,`; matching any one flag allows the trigger
- `EnableMessage`: whether this mapping participates in the rotating global announcement pool

## Global Options

- `EnableGlobalAnnouncementTimer`: enables the round-based announcement timer
- `GlobalAnnouncementIntervalSeconds`: how often one random enabled announcement is broadcast
- `UseCtrlCloseAllMenus`: reserves `Ctrl` to close the player's SwiftlyS2 menus

## Supported Mappings

- Direct keys: `ButtonE`, `ButtonR`, `ButtonShift`, `ButtonTab`, `ButtonF`
- F-key alias mappings: `ButtonF3`, `ButtonF4`

## Announcement Translations

Announcement text is no longer configured in `ButtonCommands.jsonc`. Because the supported bindings are fixed, each binding uses a fixed translation key instead:

- `buttoncommands.announcement.ButtonE`
- `buttoncommands.announcement.ButtonR`
- `buttoncommands.announcement.ButtonShift`
- `buttoncommands.announcement.ButtonTab`
- `buttoncommands.announcement.ButtonF`
- `buttoncommands.announcement.ButtonF3`
- `buttoncommands.announcement.ButtonF4`

Edit these keys in `resources/translations/zh-CN.jsonc` or `resources/translations/en.jsonc`.

The formatter passes:

- `{0}` = button display name such as `R`, `F3`, `Tab`
- `{1}` = mapped command display such as `!shop`, `!zclass`, or the original command string

## Notes

- `ButtonF3` and `ButtonF4` are config-facing names. Internally they still hook the stable client aliases `autobuy` and `rebuy`.
- When an alias-backed mapping matches, the original client alias is blocked and replaced by your configured command.
- `AdminFlag` uses SwiftlyS2 permission strings such as `admin.access`, `admin.teleport`, or `admin.*`, following the patterns shown in `sw2-mdwiki`.
- If `AdminFlag` is set, players without any of those permissions are silently ignored. The plugin does not execute the command and does not force a no-permission message.
- `Ctrl` is not a normal mapping group. It is only controlled by `UseCtrlCloseAllMenus`.
- When the player already has an SW2 menu open, this plugin suppresses its own mapped keys and `ButtonF3` or `ButtonF4` triggers so menu confirm and navigation keys keep working normally.
- For direct key hooks such as `ButtonTab`, the plugin can silently skip its own mapped command, but it does not cancel the game's native key behavior.
- The menu-close logic uses SW2 menu APIs to close the player's current or active menus.
- The announcement system no longer uses `OnTick`. On each round start it creates a 1-second repeating scheduler timer, waits for `GlobalAnnouncementIntervalSeconds`, then randomly broadcasts one enabled announcement at a time like a rotating ad.
- Announcement candidates only come from bindings with `Enable = true` and `EnableMessage = true`. Admin-only announcements are only sent to players who actually have the configured permission.

## Build

```powershell
dotnet build .\src\ButtonCommands.csproj
```
