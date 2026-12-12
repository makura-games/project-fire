using Robust.Shared.GameStates;

namespace Content.Shared._Scp.Scp3008;

[RegisterComponent, NetworkedComponent]
public sealed partial class Scp3008BackRoomTeleportTriggerComponent : Component
{
    [DataField]
    public float TeleportChance = 0.001f;

    [ViewVariables]
    public string CenterFixtureId = "Scp3008CenterFixture";

    [ViewVariables]
    public EntityUid? LinkedMap;

    [ViewVariables]
    public EntityUid? LinkedAirlock;
}
