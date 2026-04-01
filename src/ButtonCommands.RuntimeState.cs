namespace ButtonCommandsPlugin;

internal sealed class ButtonCommandsRuntimeState
{
    public required ulong SessionId { get; init; }

    public int PlayerId { get; set; }

    public Dictionary<string, float> LastTriggeredAtByBinding { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> LastTriggeredClientTickByBinding { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? LastDispatchedCommand { get; set; }

    public float LastDispatchedAt { get; set; }

    public string? LastAnnouncementBindingKey { get; set; }
}
