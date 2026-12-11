
using System.Collections.Generic;
using System.Threading;
using Content.Shared.Teleportation.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Server._Scp.GameTicking.Rules.Scp3008BackRoom;

[RegisterComponent]
public sealed partial class Scp3008BackRoomRuleComponent : Component
{
    [DataField]
    public float Scp3008AirlockChance = 0.3f;

    [DataField]
    public EntProtoId<TransformComponent> StationTeleportTargetProtoId = "Scp3008StationTeleportTarget";

    [DataField]
    public EntProtoId<PortalComponent> ReturnPortalProtoId = "Scp3008ReturnPortal";

    [ViewVariables]
    public EntityUid? BackRoomMap;

    [ViewVariables]
    public HashSet<EntityUid> ReturnPortals = new();

    [ViewVariables]
    public HashSet<EntityUid> ReturnTargets = new();

    [ViewVariables(VVAccess.ReadOnly)]
    public CancellationTokenSource TimerCancel = new();
}
