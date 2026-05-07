<div align="center">
  <a href="./README.md"><img src="https://flagcdn.com/48x36/cn.png" alt="中文" width="48" height="36" /> <strong>中文版</strong></a>
  &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
  <a href="./README.en.md"><img src="https://flagcdn.com/48x36/gb.png" alt="English" width="48" height="36" /> <strong>English</strong></a>
</div>

<hr>

如果你喜欢这个插件,可以用以下方式支持我,感谢!

If you like this plugin, you can support me in the following ways. Thank you!

[![ko-fi](https://github.com/user-attachments/assets/3c01a28f-efe2-48af-9385-cef3a99fbb8c)](https://www.ifdian.net/a/XMHHAN)
[![paypal](https://github.com/user-attachments/assets/da293573-12c8-40bc-b956-d562cd46d4ae)](https://www.paypal.com/paypalme/XMHHAN)
[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/Z8Z31PY52N)

---

# ButtonCommands

`ButtonCommands` 是一个 SwiftlyS2 插件，用于把一组固定、稳定、适合 CS2 使用的按键或别名输入映射到自定义命令，并以触发玩家自身身份执行这些命令。

它适用于希望为商店、菜单、职业选择或管理功能提供快捷键入口的服务器，而不必完全依赖聊天命令。

当前支持的输入包括：

- 直接按键：`ButtonE`、`ButtonR`、`ButtonShift`、`ButtonTab`、`ButtonF`
- 基于别名的按键：`ButtonF3`、`ButtonF4`
- 保留菜单关闭开关：`UseCtrlCloseAllMenus`

每个映射组都拥有独立的 `Enable` 开关。关闭的组不会加入运行时映射表，也不会被 Hook。

## 功能特性

- 固定且适合服务器使用的 CS2 热键映射集合
- 每个映射组可独立启用或关闭
- 每个映射组支持管理员权限限制
- 每个映射组可单独决定是否加入公告轮播池
- 提供保留按键 `Ctrl` 关闭全部 SwiftlyS2 菜单
- 当 SwiftlyS2 菜单已打开时自动屏蔽本插件热键
- 公告系统基于回合定时器实现，不依赖 `OnTick`

## 安装方式

1. 构建插件：

```powershell
dotnet build .\src\ButtonCommands.csproj
```

2. 将生成的文件放入服务器插件目录。
3. 编辑 `configs/plugins/ButtonCommands/ButtonCommands.jsonc`。
4. 如需自定义公告文本，编辑：

- `resources/translations/zh-CN.jsonc`
- `resources/translations/en.jsonc`

## 项目结构

- `src/ButtonCommands.csproj`
- `src/ButtonCommands.cs`
- `src/ButtonCommands.Config.cs`
- `src/ButtonCommands.BindingCatalog.cs`
- `src/ButtonCommands.Service.cs`
- `src/ButtonCommands.RuntimeState.cs`
- `configs/plugins/ButtonCommands/ButtonCommands.jsonc`
- `resources/translations/zh-CN.jsonc`
- `resources/translations/en.jsonc`

## 配置示例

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

## 映射字段说明

- `Enable`：这个按键组是否启用
- `Command`：触发后由该玩家执行的命令
- `AdminFlag`：留空表示所有玩家都可用；如果填写，则使用 SwiftlyS2 权限字符串，并用 `,` 分隔多个权限；命中任意一个即可使用
- `EnableMessage`：是否把该映射加入全局滚动公告池

## 全局配置项

- `EnableGlobalAnnouncementTimer`：是否启用回合制公告计时器
- `GlobalAnnouncementIntervalSeconds`：每隔多少秒随机广播一条已启用公告
- `UseCtrlCloseAllMenus`：是否把 `Ctrl` 保留为关闭玩家所有 SwiftlyS2 菜单的按键

## 支持的映射

- 直接按键：`ButtonE`、`ButtonR`、`ButtonShift`、`ButtonTab`、`ButtonF`
- F 键别名映射：`ButtonF3`、`ButtonF4`

## 公告翻译键

公告文本不再写在 `ButtonCommands.jsonc` 里。因为支持的按键已经固定，所以每个按键都使用固定翻译键：

- `buttoncommands.announcement.ButtonE`
- `buttoncommands.announcement.ButtonR`
- `buttoncommands.announcement.ButtonShift`
- `buttoncommands.announcement.ButtonTab`
- `buttoncommands.announcement.ButtonF`
- `buttoncommands.announcement.ButtonF3`
- `buttoncommands.announcement.ButtonF4`

要修改文案，请直接编辑：

- `resources/translations/zh-CN.jsonc`
- `resources/translations/en.jsonc`

格式化参数如下：

- `{0}` = 按键显示名称，例如 `R`、`F3`、`Tab`
- `{1}` = 映射后的命令显示文本，例如 `!shop`、`!zclass`，或者原始命令字符串

## 行为说明

- `ButtonF3` 和 `ButtonF4` 是面向配置文件的命名，内部仍然分别基于客户端稳定别名 `autobuy` 和 `rebuy` 实现。
- 当别名型映射命中后，原始客户端别名会被拦截，并替换为配置中的命令。
- `AdminFlag` 使用 SwiftlyS2 的权限格式，例如 `admin.access`、`admin.teleport`、`admin.*`，规则参考 `sw2-mdwiki`。
- 如果填写了 `AdminFlag`，无权限玩家会被静默忽略，不会执行命令，也不会额外收到无权限提示。
- `Ctrl` 不是普通可配置按键组，它只由 `UseCtrlCloseAllMenus` 控制。
- 一旦 `ButtonF3` 或 `ButtonF4` 已启用映射，本插件就会始终拦截原生 `autobuy` / `rebuy`。如果玩家当前已经打开 SwiftlyS2 菜单，它会吞掉原始别名，但不会继续执行自己映射的快捷命令，以避免菜单冲突。
- 对于 `ButtonTab` 这类直接按键 Hook，本插件只能静默跳过自己的映射命令，不会去取消游戏原生按键行为。
- 菜单关闭逻辑使用 SwiftlyS2 的菜单 API 来关闭玩家当前菜单和活动菜单。
- 公告系统不再使用 `OnTick`。现在会在每回合开始时创建一个 1 秒循环的 Scheduler Timer，并在达到 `GlobalAnnouncementIntervalSeconds` 后随机滚动播放 1 条公告。
- 公告随机池会按照接收者单独过滤：普通玩家只会在普通公告里随机，管理员则会在自己有权限接收的公告池里随机，因此普通玩家不会收到管理员命令公告。

## 构建

```powershell
dotnet build .\src\ButtonCommands.csproj
```
