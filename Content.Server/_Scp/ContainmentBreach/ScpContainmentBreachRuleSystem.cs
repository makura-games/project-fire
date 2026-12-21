using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.GameTicking.Rules;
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
using Content.Shared._Scp.GameTicking.Rules.ContainmentBreachRuleSystem;
using Content.Shared._Scp.Mobs.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.IoC;

namespace Content.Server._Scp.GameTicking.Rules.ContainmentBreachRuleSystem;

public sealed partial class ScpContainmentBreachRuleSystem : GameRuleSystem<ScpContainmentBreachRuleComponent>
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _entityLookup = default!;
    [Dependency] private AlertLevelSystem _alertLevel = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ApcSystem _apc = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private AccessReaderSystem _accessReader = default!;
    [Dependency] private WeldableSystem _weldable = default!;

    protected override void Started(EntityUid uid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);
        component.TriggerTime = _timing.CurTime + component.DelayTime;
    }

    protected override void ActiveTick(EntityUid uuid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uuid, component, gameRule, frameTime);

        if (!component.IsBreached && _timing.CurTime > component.TriggerTime)
        {
            ContainmentBreach(component);
            component.IsBreached = true;
            component.TriggerTime = _timing.CurTime + component.DelayTimeAPC;
            return;
        }

        if(!component.EnableAPC && _timing.CurTime > component.TriggerTime)
        {
            component.EnableAPC = true;
            return;
        }
    }

    private void ContainmentBreach(ScpContainmentBreachRuleComponent component)
    {
        var markers = EntityQueryEnumerator<ScpDoorMarkComponent>();
        while (markers.MoveNext(out var uid, out _))
        {
            var mapCoords = _transform.GetMapCoordinates(uid);
            var entityDoors = _entityLookup.GetEntitiesInRange<DoorComponent>(mapCoords, 0.5f);
            foreach (var door in entityDoors)
            {
                if (_accessReader.GetMainAccessReader(door.Owner, out var access))
                    _accessReader.SetActive(access.Value, false);

                if (TryComp<WeldableComponent>(door.Owner, out var weldable) && weldable.IsWelded)
                    _weldable.SetWeldedState(door.Owner, false, weldable);

                if (TryComp<ApcPowerReceiverComponent>(door.Owner, out var power))
                   power.NeedsPower = false;
                if(TryComp<DoorBoltComponent>(door.Owner, out var bolt) && bolt.BoltsDown)
                    _door.SetBoltsDown((door.Owner, bolt), false);
                
                _door.TryOpen(door.Owner, door.Comp);

                if (TryComp<DoorBoltComponent>(door.Owner, out bolt))
                    _door.SetBoltsDown((door.Owner, bolt), true);
                if (TryComp<ApcPowerReceiverComponent>(door.Owner, out power))
                   power.NeedsPower = true;
            }
        }

        var apc = EntityQueryEnumerator<ApcComponent>();
            while (apc.MoveNext(out var uid, out var comp))
                if (comp.MainBreakerEnabled)
                {
                    comp.MainBreakerEnabled = false;
                    if (TryComp<PowerNetworkBatteryComponent>(uid, out var battery))
                        battery.CanDischarge = false;
                    _apc.UpdateApcState(uid, comp);
                    _apc.UpdateUIState(uid, comp);
                }

        _audio.PlayGlobal(component.ToggleSound, Filter.Broadcast(), recordReplay: true);
        _audio.PlayGlobal(component.BreachMusic, Filter.Broadcast(), recordReplay: true, AudioParams.Default.WithLoop(true).WithVolume(-4f));

        var stationQuery = EntityQueryEnumerator<StationDataComponent>();
        while (stationQuery.MoveNext(out var uid, out _))
            _alertLevel.SetLevel(uid, "scpBlack", playSound: true, announce: true, force: true);
    }
}
