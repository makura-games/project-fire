
using System.Collections.Generic;
using System.Threading;
using Content.Shared.Teleportation.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Physics;
using Robust.Shared.Prototypes;

namespace Content.Server._Scp.GameTicking.Rules.Scp3008BackRoom;

[RegisterComponent]
public sealed partial class Scp3008BackRoomRuleComponent : Component
{
    [DataField]
    public float Scp3008AirlockChance = 0.03f;

    [DataField]
    public EntProtoId<TransformComponent> StationTeleportTargetProtoId = "Scp3008StationTeleportTarget";

    [DataField]
    public EntProtoId<PortalComponent> ReturnPortalProtoId = "Scp3008ReturnPortal";

    [DataField]
    public EntProtoId<FixturesComponent> TeleportTriggerProtoId = "Scp3008TeleportTrigger";

    [ViewVariables]
    public EntityUid? BackRoomMap;

    [ViewVariables]
    public HashSet<EntityUid> ReturnPortals = new();

    [ViewVariables]
    public HashSet<EntityUid> ReturnTargets = new();

    [ViewVariables(VVAccess.ReadOnly)]
    public CancellationTokenSource TimerCancel = new();
}
