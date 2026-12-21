using Robust.Shared.GameObjects;
using Robust.Shared.Timing;
using Robust.Shared.Audio;

namespace Content.Shared._Scp.GameTicking.Rules.ContainmentBreachRuleSystem;

[RegisterComponent]
public sealed partial class ScpContainmentBreachRuleComponent : Component
{
    [DataField]
    public TimeSpan DelayTime = TimeSpan.FromSeconds(600);

    [DataField]
    public TimeSpan DelayTimeAPC = TimeSpan.FromSeconds(600);

    [DataField]
    public SoundSpecifier ToggleSound = new SoundPathSpecifier("/Audio/_Scp/Effects/Blackout/lever_toggled.ogg");

    [DataField]
    public SoundSpecifier BreachMusic = new SoundPathSpecifier("/Audio/_Scp/Misc/SCPCBMenuTheme.ogg");

    [ViewVariables]
    public bool IsBreached = false;
    
    [ViewVariables]
    public bool EnableAPC = false;

    [ViewVariables]
    public TimeSpan  TriggerTime;
}
