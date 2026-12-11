using Robust.Shared.GameStates;

namespace Content.Shared._Scp.Scp3008;

[RegisterComponent, NetworkedComponent]
public sealed partial class Scp3008BackRoomDoorComponent : Component
{
    [DataField]
    public float TeleportChance = 0.01f;
}
