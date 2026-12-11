using Content.Shared.Access;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.AlertLevel;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Station.Components;
using Content.Shared.Tools.Systems;
using Content.Shared.Tools.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Power.Components;
using Content.Shared.GameTicking.Components;

using Robust.Shared.Audio.Systems;
using Robust.Shared.Audio;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.GameTicking.Rules;

using Content.Shared._Scp.GameTicking.Rules;
using Content.Shared._Scp.GameTicking.Rules.ContainmentBreachSystem;
using Content.Shared._Scp.Mobs.Components;

namespace Content.Server._Scp.GameTicking.Rules.ContainmentBreachSystem;

public sealed partial class ScpContainmentBreachRuleSystem : GameRuleSystem<ScpContainmentBreachRuleComponent>
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _entitylookup = default!;
    [Dependency] private AlertLevelSystem _alertLevel = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ApcSystem _apc = default!;
    [Dependency] private BatterySystem _battery = default!;
    [Dependency] private IGameTiming _timming = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private AccessReaderSystem _accessReader = default!;
    [Dependency] private WeldableSystem _weldable = default!;

    private static readonly HashSet<string> ParentDoors = ["BlastDoor", "ScpBlastDoor", "ScpDoubleBlastDoor"];

    protected override void Started(EntityUid uid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);
        component.TriggerTime = _timming.CurTime + component.Time;
    }

    protected override void ActiveTick(EntityUid uuid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uuid, component, gameRule, frameTime);

        if (component.AlivePlayers < component.NeedPlayer)
        {
            var alivePlayers = 0;
            var playerQuery = AllEntityQuery<ActorComponent, MobStateComponent>();
            while (playerQuery.MoveNext(out _, out _, out var comp2))
                if (comp2.CurrentState == MobState.Alive)
                    alivePlayers++;

            if (alivePlayers < component.NeedPlayer)
            {
                component.TriggerTime = _timming.CurTime + component.Time;
                return;
            }
            component.AlivePlayers = alivePlayers;
        }

        if (!component.Breach && _timming.CurTime > component.TriggerTime)
        {
            ContainmentBreach();
            component.Breach = true;
            return;
        }

        if (component.Breach)
        {
            var apc = EntityQueryEnumerator<ApcComponent>();
            while (apc.MoveNext(out var uid, out var comp1))
                if (comp1.MainBreakerEnabled)
                    _apc.ApcToggleBreaker(uid, comp1);

            var smes = EntityQueryEnumerator<PowerNetworkBatteryComponent, BatteryComponent>();
            while (smes.MoveNext(out var uid, out _, out var comp2))
                _battery.SetCharge((uid, comp2), 0f);
        }
    }

    private void ContainmentBreach()
    {
        _audio.PlayGlobal("/Audio/_Scp/Effects/Blackout/lever_toggled.ogg", Filter.Broadcast(), recordReplay: true);

        var doorQuery = EntityQueryEnumerator<DoorComponent, AccessReaderComponent, DoorBoltComponent>();
        while (doorQuery.MoveNext(out var uid, out var comp1, out var comp2, out var comp3))
        {
            var alo = comp2.AccessListsOriginal;

            if (alo == null || alo.Count == 0)
                continue;

            if (alo[0].Contains("Safe") || alo[0].Contains("Euclid") || alo[0].Contains("Keter"))
            {
                if (TryComp<WeldableComponent>(uid, out var weldable) && weldable.IsWelded)
                    _weldable.SetWeldedState((uid, weldable), false);
                
                _door.SetState(uid, DoorState.Opening, comp1);
                _accessReader.SetActive((uid, comp2), false);
                _door.SetBoltsDown((uid, comp3), false);
            }
        }

        var hardDoorQuery = AllEntityQuery<ScpComponent, ActorComponent>();
        while (hardDoorQuery.MoveNext(out var uid, out var comp1, out _))
        {
            if (comp1.Class == Classification.Safe
            ||  comp1.Class == Classification.Euclid
            ||  comp1.Class == Classification.Keter)
            {
                var mapCoords = _transform.GetMapCoordinates(uid);
                var entityDoors = _entitylookup.GetEntitiesInRange<DoorComponent>(mapCoords, 15f);
                foreach (var door in entityDoors)
                {
                    var proto = Prototype(door.Owner);
                    if (proto == null || ParentDoors.Contains(proto.ID)  || (proto.Parents != null && ParentDoors.Overlaps(proto.Parents)))
                        continue;

                    if (TryComp<WeldableComponent>(door.Owner, out var weldable) && weldable.IsWelded)
                        _weldable.SetWeldedState((door.Owner, weldable), false);

                    _door.SetState(door.Owner, DoorState.Opening, door.Comp);
                }
            }
        }

        var stationQuery = EntityQueryEnumerator<StationDataComponent>();
        while (stationQuery.MoveNext(out var uid, out _))
            _alertLevel.SetLevel(uid, "scpBlack", playSound: true, announce: true, force: true);
    }
}
