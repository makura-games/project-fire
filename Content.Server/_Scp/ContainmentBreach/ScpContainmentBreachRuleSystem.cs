using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.AlertLevel;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Station.Components;
using Content.Shared.Tools.Systems;
using Content.Shared.Tools.Components;
using Content.Shared.Power.Components;
using Content.Shared.GameTicking.Components;

using Robust.Shared.Audio.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.IoC;

using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.GameTicking.Rules;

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
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private AccessReaderSystem _accessReader = default!;
    [Dependency] private WeldableSystem _weldable = default!;

    protected override void Started(EntityUid uid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);
        component.TriggerTime = _timing.CurTime + component.Time;
    }

    protected override void ActiveTick(EntityUid uuid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uuid, component, gameRule, frameTime);

        if (!component.Breach && _timing.CurTime > component.TriggerTime)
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

        var markers = EntityQueryEnumerator<ScpDoorMarkComponent>();
        while (markers.MoveNext(out var uid, out _))
        {
            var mapCoords = _transform.GetMapCoordinates(uid);
            var entityDoors = _entitylookup.GetEntitiesInRange<DoorComponent>(mapCoords, 0.5f);
            foreach (var door in entityDoors)
            {
                if (_accessReader.GetMainAccessReader(door.Owner, out var access))
                    _accessReader.SetActive(access.Value, false);

                if (TryComp<WeldableComponent>(door.Owner, out var weldable) && weldable.IsWelded)
                    _weldable.SetWeldedState(door.Owner, false, weldable);

                if (TryComp<ApcPowerReceiverComponent>(door.Owner, out var power))
    {               power.NeedsPower = false;
                if(TryComp<DoorBoltComponent>(door.Owner, out var bolt) && bolt.BoltsDown)
                    _door.SetBoltsDown((door.Owner, bolt), false);
                
                door.door.Comp.Partial = false;
                _door.SetState(door.Owner, DoorState.Opening, door.Comp);

                if(TryComp<DoorBoltComponent>(door.Owner, out var bolt))
                    _door.SetBoltsDown((door.Owner, bolt), true);
                if (TryComp<ApcPowerReceiverComponent>(door.Owner, out var power))
    {               power.NeedsPower = true;
            }
        }

        var stationQuery = EntityQueryEnumerator<StationDataComponent>();
        while (stationQuery.MoveNext(out var uid, out _))
            _alertLevel.SetLevel(uid, "scpBlack", playSound: true, announce: true, force: true);
    }
}
