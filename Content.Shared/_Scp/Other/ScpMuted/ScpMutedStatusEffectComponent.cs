using Robust.Shared.GameStates;

namespace Content.Shared._Scp.Other.ScpMuted;

/// <summary>
/// Marks a status effect that prevents speaking.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ScpMutedStatusEffectComponent : Component
{
    /// <summary>
    /// Popup shown when speech is blocked.
    /// </summary>
    [DataField, AutoNetworkedField]
    public LocId SpeakPopup = "speech-muted";

    /// <summary>
    /// Popup shown when screaming is blocked.
    /// </summary>
    [DataField, AutoNetworkedField]
    public LocId ActionPopup = "speech-muted";
}
