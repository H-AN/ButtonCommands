namespace ButtonCommandsPlugin;

public sealed class ButtonCommandsBindingCatalog
{
    private static readonly BindingGroupDefinition[] KeyBindingDefinitions =
    [
        new("ButtonE", static config => config.ButtonE),
        new("ButtonR", static config => config.ButtonR),
        new("ButtonShift", static config => config.ButtonShift),
        new("ButtonTab", static config => config.ButtonTab),
        new("ButtonF", static config => config.ButtonF)
    ];

    private static readonly AliasBindingDefinition[] AliasBindingDefinitions =
    [
        new("ButtonF3", ["autobuy"], static config => config.ButtonF3),
        new("ButtonF4", ["rebuy"], static config => config.ButtonF4)
    ];

    private static readonly Dictionary<string, string> KeyNameToBindingKey = new(StringComparer.OrdinalIgnoreCase)
    {
        ["E"] = "ButtonE",
        ["R"] = "ButtonR",
        ["Shift"] = "ButtonShift",
        ["Shift2"] = "ButtonShift",
        ["LeftShift"] = "ButtonShift",
        ["RightShift"] = "ButtonShift",
        ["Tab"] = "ButtonTab",
        ["F"] = "ButtonF"
    };

    public static ButtonCommandsBindingCatalog Empty { get; } = new(
        new Dictionary<string, ConfiguredBinding>(StringComparer.OrdinalIgnoreCase),
        new Dictionary<string, ConfiguredBinding>(StringComparer.OrdinalIgnoreCase),
        [],
        ctrlClosesMenus: false);

    private readonly IReadOnlyDictionary<string, ConfiguredBinding> _keyBindings;
    private readonly IReadOnlyDictionary<string, ConfiguredBinding> _aliasBindings;

    private ButtonCommandsBindingCatalog(
        IReadOnlyDictionary<string, ConfiguredBinding> keyBindings,
        IReadOnlyDictionary<string, ConfiguredBinding> aliasBindings,
        IReadOnlyList<ConfiguredBinding> announcementBindings,
        bool ctrlClosesMenus)
    {
        _keyBindings = keyBindings;
        _aliasBindings = aliasBindings;
        AnnouncementBindings = announcementBindings;
        CtrlClosesMenus = ctrlClosesMenus;
    }

    public bool NeedKeyHook => CtrlClosesMenus || _keyBindings.Count > 0;

    public bool NeedAliasHook => _aliasBindings.Count > 0;

    public bool NeedAnnouncementTimer => AnnouncementBindings.Count > 0;

    public bool CtrlClosesMenus { get; }

    public IReadOnlyList<ConfiguredBinding> AnnouncementBindings { get; }

    public static ButtonCommandsBindingCatalog Build(ButtonCommandsConfig config)
    {
        var keyBindings = new Dictionary<string, ConfiguredBinding>(StringComparer.OrdinalIgnoreCase);
        var aliasBindings = new Dictionary<string, ConfiguredBinding>(StringComparer.OrdinalIgnoreCase);
        var announcementBindings = new List<ConfiguredBinding>();

        foreach (var definition in KeyBindingDefinitions)
        {
            if (!TryCreateBinding(definition.BindingKey, definition.GetValue(config), out var binding))
            {
                continue;
            }

            keyBindings[definition.BindingKey] = binding;
            TryAddAnnouncementBinding(binding, announcementBindings);
        }

        foreach (var definition in AliasBindingDefinitions)
        {
            if (!TryCreateBinding(definition.BindingKey, definition.GetValue(config), out var binding))
            {
                continue;
            }

            foreach (var token in definition.Tokens)
            {
                aliasBindings[token] = binding;
            }

            TryAddAnnouncementBinding(binding, announcementBindings);
        }

        return new ButtonCommandsBindingCatalog(
            keyBindings,
            aliasBindings,
            announcementBindings,
            config.UseCtrlCloseAllMenus);
    }

    public bool TryGetKeyBinding(string keyKindName, out ConfiguredBinding binding)
    {
        binding = default;

        if (string.IsNullOrWhiteSpace(keyKindName))
        {
            return false;
        }

        if (!KeyNameToBindingKey.TryGetValue(keyKindName.Trim(), out var bindingKey))
        {
            return false;
        }

        return _keyBindings.TryGetValue(bindingKey, out binding);
    }

    public bool TryGetAliasBinding(string commandLine, out ConfiguredBinding binding)
    {
        binding = default;

        var token = ParseFirstToken(commandLine);
        if (token.Length == 0)
        {
            return false;
        }

        return _aliasBindings.TryGetValue(token, out binding);
    }

    private static bool TryCreateBinding(
        string bindingKey,
        ButtonCommandsBindingGroupConfig? group,
        out ConfiguredBinding binding)
    {
        binding = default;

        if (group is null || !group.Enable)
        {
            return false;
        }

        var command = Normalize(group.Command);
        if (command is null)
        {
            return false;
        }

        binding = new ConfiguredBinding(
            bindingKey,
            command,
            Normalize(group.AdminFlag),
            group.EnableMessage);
        return true;
    }

    private static void TryAddAnnouncementBinding(
        ConfiguredBinding binding,
        List<ConfiguredBinding> announcementBindings)
    {
        if (!binding.EnableMessage)
        {
            return;
        }

        announcementBindings.Add(binding);
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static string ParseFirstToken(string? commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return string.Empty;
        }

        var span = commandLine.AsSpan().TrimStart();
        if (span.Length == 0)
        {
            return string.Empty;
        }

        var length = 0;
        while (length < span.Length && !char.IsWhiteSpace(span[length]))
        {
            length++;
        }

        return length == 0
            ? string.Empty
            : span[..length].ToString();
    }

    public readonly record struct ConfiguredBinding(
        string BindingKey,
        string Command,
        string? AdminFlag,
        bool EnableMessage);

    private readonly record struct BindingGroupDefinition(
        string BindingKey,
        Func<ButtonCommandsConfig, ButtonCommandsBindingGroupConfig> GetValue);

    private readonly record struct AliasBindingDefinition(
        string BindingKey,
        string[] Tokens,
        Func<ButtonCommandsConfig, ButtonCommandsBindingGroupConfig> GetValue);
}
