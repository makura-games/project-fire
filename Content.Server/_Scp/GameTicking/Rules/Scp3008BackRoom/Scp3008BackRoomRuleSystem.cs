using System.Linq;
using System.Threading.Tasks;
using Content.Server.Atmos.EntitySystems;
using Content.Server.GameTicking.Rules;
using Content.Server.Lightning.Components;
using Content.Server.Procedural;
using Content.Server._Sunrise.Helpers;
using Content.Shared._Scp.Scp3008;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Doors.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Gravity;
using Content.Shared.Light.Components;
using Content.Shared.Procedural;
using Content.Shared.Teleportation.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Physics.Events;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Map;
using Content.Server.Station.Systems;
using Content.Shared._Sunrise.Helpers;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Collision.Shapes;
using Robust.Shared.Physics.Components;
using Content.Shared.Physics;

namespace Content.Server._Scp.GameTicking.Rules.Scp3008BackRoom;

public sealed partial class Scp3008BackRoomRuleSystem : GameRuleSystem<Scp3008BackRoomRuleComponent>
{
    [Dependency] private MapSystem _map = default!;
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private DungeonSystem _dungeon = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private SunriseHelpersSystem _helpers = default!;
    [Dependency] private LinkedEntitySystem _link = default!;
    [Dependency] private FixtureSystem _fixture = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IRobustRandom _random = default!;

    private static readonly TimeSpan PortalActivationDelay = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan PortalLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan PortalCooldown = TimeSpan.FromMinutes(20);

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<Scp3008BackRoomTeleportTriggerComponent, StartCollideEvent>(OnTriggerCollide);
    }

    protected override void Started(EntityUid uid, Scp3008BackRoomRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);

        var query = EntityQueryEnumerator<ActiveGameRuleComponent, Scp3008BackRoomRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var ruleUid, out _, out _, out _))
        {
            if (ruleUid == uid)
                continue;

            GameTicker.EndGameRule(uid);
        }

        _ = CreateDungeon(uid, component);

        if (!_helpers.TryGetRandomStation(out var station))
            return;

        var airlocks = _helpers.GetAll<AirlockComponent>()
            .Where(ent => _station.GetOwningStation(ent) == station)
            .ToList()
            .ShuffleRobust(_random)
            .TakePercentage(component.Scp3008AirlockChance);

        foreach (var airlock in airlocks)
        {
            var triggerEnt = Spawn(component.TeleportTriggerProtoId, Transform(airlock).Coordinates);

            if (!TryComp<Scp3008BackRoomTeleportTriggerComponent>(triggerEnt, out var teleportTriggerComp))
                continue;

            teleportTriggerComp.LinkedAirlock = airlock;
        }
    }

    protected override void Ended(EntityUid uid, Scp3008BackRoomRuleComponent component, GameRuleComponent gameRule,
        GameRuleEndedEvent args)
    {
        base.Ended(uid, component, gameRule, args);

        component.TimerCancel.Cancel();
        RemoveTemporaryEntities(component);

        var triggers = _helpers.GetAll<Scp3008BackRoomTeleportTriggerComponent>();
        foreach (var trigger in triggers)
        {
            QueueDel(trigger);
        }

        if (component.BackRoomMap == null)
            return;

        var query = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (query.MoveNext(out var playerUid, out _, out var xform))
        {
            if (xform.MapID != Transform(component.BackRoomMap.Value).MapID)
                continue;

            if (!_helpers.TryFindRandomTile(out _, out var _, out var _, out var coords))
                return;

            _transform.SetCoordinates(playerUid, coords);
        }
    }
    private void OnTriggerCollide(Entity<Scp3008BackRoomTeleportTriggerComponent> ent, ref StartCollideEvent args)
    {
        if (args.OurFixtureId != ent.Comp.CenterFixtureId)
            return;

        if (!HasComp<ActorComponent>(args.OtherEntity))
            return;

        if (!Exists(ent.Comp.LinkedAirlock))
        {
            QueueDel(ent);
            return;
        }

        var rules = EntityQueryEnumerator<ActiveGameRuleComponent, Scp3008BackRoomRuleComponent, GameRuleComponent>();
        while (rules.MoveNext(out var rule, out _, out var component, out _))
        {
            if (component.BackRoomMap is not { } map)
                continue;

            if (!Exists(map))
                continue;

            if (!_random.Prob(ent.Comp.TeleportChance))
                return;

            var marks = _helpers.GetAll<Scp3008BackRoomMarkComponent>()
                .Where(mark => Transform(mark.Owner).MapID == Transform(map).MapID)
                .Select(mark => mark.Owner)
                .ToList();
            if (marks.Count == 0)
                continue;

            var target = _random.Pick(marks);
            _transform.SetCoordinates(args.OtherEntity, Transform(target).Coordinates);
            return;
        }
    }

    private async Task CreateDungeon(EntityUid rule, Scp3008BackRoomRuleComponent component)
    {
        if (!Exists(rule) || !GameTicker.IsGameRuleActive(rule))
            return;

        var map = _map.CreateMap(out var mapId);
        var gravity = EnsureComp<GravityComponent>(map);
        gravity.Enabled = true;
        Dirty(map, gravity);

        RemCompDeferred<MapLightComponent>(map);
        RemCompDeferred<LightCycleComponent>(map);
        RemCompDeferred<LightningComponent>(map);

        EnsureComp<MapAtmosphereComponent>(map);
        EnsureComp<Scp3008BackRoomMapComponent>(map);

        _atmosphere.SetMapSpace(map, false);

        var moles = new float[Atmospherics.AdjustedNumberOfGases];
        moles[(int)Gas.Oxygen] = 21.824779f;
        moles[(int)Gas.Nitrogen] = 82.10312f;

        var mixture = new GasMixture(moles, Atmospherics.T20C);

        _atmosphere.SetMapAtmosphere(map, false, mixture);

        var gridComp = EnsureComp<MapGridComponent>(map);
        ProtoId<DungeonConfigPrototype> toIndex = "3008";

        await _dungeon.GenerateDungeonAsync(ProtoMan.Index<DungeonConfigPrototype>(toIndex), map, gridComp, Vector2i.Zero, _random.Next());
        component.BackRoomMap = map;

        Timer.Spawn(PortalActivationDelay, () => ActivateReturnPortals(rule, component), component.TimerCancel.Token);
    }

    private void ActivateReturnPortals(EntityUid rule, Scp3008BackRoomRuleComponent component)
    {
        if (!CanRun(rule, component) || component.BackRoomMap is not { } map)
            return;

        RemoveTemporaryEntities(component);

        var marks = _helpers.GetAll<Scp3008BackRoomMarkComponent>()
            .Where(ent => Transform(ent).MapID == Transform(component.BackRoomMap.Value).MapID)
            .ToList();

        var targetMark = _random.Pick(marks);
        if (!_helpers.TryFindRandomTile(out _, out _, out _, out var targetCoordinates))
            return;

        var target = Spawn(component.StationTeleportTargetProtoId, targetCoordinates);
        var portal = Spawn(component.ReturnPortalProtoId, new EntityCoordinates(map, _transform.GetMapCoordinates(targetMark).Position));
        component.ReturnTargets.Add(target);
        component.ReturnPortals.Add(portal);

        _link.OneWayLink(portal, target);

        Timer.Spawn(PortalLifetime, () => DeactivateReturnPortals(rule, component), component.TimerCancel.Token);
    }

    private void DeactivateReturnPortals(EntityUid rule, Scp3008BackRoomRuleComponent component)
    {
        if (!CanRun(rule, component))
            return;

        RemoveTemporaryEntities(component);
        Timer.Spawn(PortalCooldown, () => ActivateReturnPortals(rule, component), component.TimerCancel.Token);
    }

    private void RemoveTemporaryEntities(Scp3008BackRoomRuleComponent component)
    {
        foreach (var portal in component.ReturnPortals)
        {
            if (!TryQueueDel(portal))
                continue;
        }

        foreach (var target in component.ReturnTargets)
        {
            if (!TryQueueDel(target))
                continue;
        }

        component.ReturnPortals.Clear();
        component.ReturnTargets.Clear();
    }

    private bool CanRun(EntityUid rule, Scp3008BackRoomRuleComponent component)
    {
        return Exists(rule)
            && GameTicker.IsGameRuleActive(rule)
            && component.BackRoomMap is { } map
            && Exists(map);
    }
}
