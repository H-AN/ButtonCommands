namespace ButtonCommandsPlugin;

public sealed class ButtonCommandsConfig
{
    public bool Enable { get; set; } = true;

    public bool AllowBots { get; set; } = false;

    public bool TriggerOnlyOnPressed { get; set; } = true;

    public int PerBindingCooldownMs { get; set; } = 120;

    public bool EnableGlobalAnnouncementTimer { get; set; } = true;

    public float GlobalAnnouncementIntervalSeconds { get; set; } = 90.0f;

    public bool UseCtrlCloseAllMenus { get; set; } = true;

    public ButtonCommandsBindingGroupConfig ButtonE { get; set; } = new();

    public ButtonCommandsBindingGroupConfig ButtonR { get; set; } = new();

    public ButtonCommandsBindingGroupConfig ButtonShift { get; set; } = new();

    public ButtonCommandsBindingGroupConfig ButtonTab { get; set; } = new();

    public ButtonCommandsBindingGroupConfig ButtonF { get; set; } = new();

    public ButtonCommandsBindingGroupConfig ButtonF3 { get; set; } = new();

    public ButtonCommandsBindingGroupConfig ButtonF4 { get; set; } = new();

    public ButtonCommandsConfig Clone()
    {
        return new ButtonCommandsConfig
        {
            Enable = Enable,
            AllowBots = AllowBots,
            TriggerOnlyOnPressed = TriggerOnlyOnPressed,
            PerBindingCooldownMs = PerBindingCooldownMs,
            EnableGlobalAnnouncementTimer = EnableGlobalAnnouncementTimer,
            GlobalAnnouncementIntervalSeconds = GlobalAnnouncementIntervalSeconds,
            UseCtrlCloseAllMenus = UseCtrlCloseAllMenus,
            ButtonE = ButtonE.Clone(),
            ButtonR = ButtonR.Clone(),
            ButtonShift = ButtonShift.Clone(),
            ButtonTab = ButtonTab.Clone(),
            ButtonF = ButtonF.Clone(),
            ButtonF3 = ButtonF3.Clone(),
            ButtonF4 = ButtonF4.Clone()
        };
    }
}

public sealed class ButtonCommandsBindingGroupConfig
{
    public bool Enable { get; set; } = false;

    public string Command { get; set; } = string.Empty;

    public string AdminFlag { get; set; } = string.Empty;

    public bool EnableMessage { get; set; } = false;

    public ButtonCommandsBindingGroupConfig Clone()
    {
        return new ButtonCommandsBindingGroupConfig
        {
            Enable = Enable,
            Command = Command,
            AdminFlag = AdminFlag,
            EnableMessage = EnableMessage
        };
    }
}
