using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.GameTicking.Rules;
using Content.Server.Chat.Managers;
using Content.Server.Station.Systems;
using Content.Server.Station.Components;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.AlertLevel;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Station.Components;
using Content.Shared.Chat;
using Content.Shared.Tools.Systems;
using Content.Shared.Tools.Components;
using Content.Shared.Power.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared._Scp.GameTicking.Rules.ContainmentBreachRuleSystem;
using Content.Shared._Scp.Mobs.Components;
using Content.Shared._Scp.CharacterInfo.EmployeeClass;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.IoC;
using Robust.Shared.Localization;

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
    [Dependency] private StationSystem _station = default!;
    [Dependency] private IChatManager _chatManager = default!;

    protected override void Started(EntityUid uid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);

        // Высчитывает время срабатывания режима.
        component.TriggerTime = _timing.CurTime + component.DelayTime;
    }

    protected override void ActiveTick(EntityUid uuid, ScpContainmentBreachRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uuid, component, gameRule, frameTime);

        if (!component.IsBreached && _timing.CurTime > component.TriggerTime)
        {
            ContainmentBreach(component);
            component.IsBreached = true;
            
            // Высчитывает время срабатывания ЛКП.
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
        // Открытие всех дверей/шлюзов/ворот, на тайтл которых поставлен "ScpDoorMark" метка с "ScpDoorMarkComponent".
        // Автоматически разваривает
        // Автоматически поднимает болты и после, опускает болты
        // Автоматически снимает доступа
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

        // Переключение кода "Чёрный код" и ЛКП на всех станциях, кроме РУ. 
        var stationQuery = EntityQueryEnumerator<StationDataComponent, StationEventEligibleComponent>();
        while (stationQuery.MoveNext(out var uid, out _, out _))
        {
            _alertLevel.SetLevel(uid, "scpBlack", playSound: true, announce: true, force: true);
            
            // Переключение всех ЛКП в неактивный режим. 
            // Работает даже на дебагнутых ЛКП.
            var apc = EntityQueryEnumerator<ApcComponent, TransformComponent>();
            while (apc.MoveNext(out var uuid, out var comp1, out var comp2))
            {
                if (_station.GetOwningStation(uuid, comp2) != uid)
                    continue;

                if (comp1.MainBreakerEnabled)
                {
                    comp1.MainBreakerEnabled = false;
                    if (TryComp<PowerNetworkBatteryComponent>(uuid, out var battery))
                        battery.CanDischarge = false;
                    _apc.UpdateApcState(uuid, comp1);
                    _apc.UpdateUIState(uuid, comp1);
                }
            }
        }

        _audio.PlayGlobal(component.ToggleSound, Filter.Broadcast(), recordReplay: true);
        _audio.PlayGlobal(component.BreachMusic, Filter.Broadcast(), recordReplay: true, AudioParams.Default.WithLoop(true).WithVolume(-4f));

        // Вывод сообщения игрокам на SCP.
        var filterSCP = Filter.Empty();
        var querySCP = EntityQueryEnumerator<ScpComponent, ActorComponent>();
        while (querySCP.MoveNext(out _, out _, out var p))
            filterSCP.AddPlayer(p.PlayerSession);
        _chatManager.ChatMessageToManyFiltered(
            filterSCP, 
            ChatChannel.Server, 
            Loc.GetString(component.BreachMessageSCP), 
            $"[color=green][bold]{Loc.GetString(component.BreachMessageSCP)}[/bold][/color]", 
            EntityUid.Invalid, false, true,
            null, null, 0f);

        // Вывод сообщения игрокам на D-Class И Staff.
        var filterDClass = Filter.Empty();
        var filterStaff = Filter.Empty();
        var queryPlayer = EntityQueryEnumerator<EmployeeClassComponent, ActorComponent>();
        while (queryPlayer.MoveNext(out _, out var comp1, out var p))
            if (comp1.Class == EmployeeClass.D)
                filterDClass.AddPlayer(p.PlayerSession);
            else
                filterStaff.AddPlayer(p.PlayerSession);
        _chatManager.ChatMessageToManyFiltered(
            filterDClass, 
            ChatChannel.Server, 
            Loc.GetString(component.BreachMessageDClass), 
            $"[color=red][bold]{Loc.GetString(component.BreachMessageDClass)}[/bold][/color]", 
            EntityUid.Invalid, false, true,
            null, null, 0f);
        _chatManager.ChatMessageToManyFiltered(
            filterStaff, ChatChannel.Server, 
            Loc.GetString(component.BreachMessageStaff), 
            $"[color=orange][bold]{Loc.GetString(component.BreachMessageStaff)}[/bold][/color]", 
            EntityUid.Invalid, false, true,
            null, null, 0f);
    }
}
