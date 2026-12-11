using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.Shared._Scp.GameTicking.Rules.ContainmentBreachSystem;

[RegisterComponent]
public sealed partial class ScpModeContainmentBreachRuleComponent : Component
{
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan Time = TimeSpan.FromSeconds(60 * 20);

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public int NeedPlayer = 20;

    [ViewVariables(VVAccess.ReadWrite)]
    public bool Breach = false;

    public TimeSpan  TriggerTime;
    public int AlivePlayers = 0;
}
