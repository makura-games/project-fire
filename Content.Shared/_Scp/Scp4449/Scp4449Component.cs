using Robust.Shared.GameStates;

namespace Content.Shared._Scp.Scp4449;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class Scp4449Component : Component
{
    [DataField, AutoNetworkedField]
    public float AttackRateMultiplier = 3.0f;

    [DataField, AutoNetworkedField]
    public float DamageMultiplier = 0.5f;
}
