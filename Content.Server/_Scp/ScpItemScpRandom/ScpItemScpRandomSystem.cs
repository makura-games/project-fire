using Content.Shared._Scp.Mobs.Components;
using Content.Shared.GameTicking;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Scp.ScpItemScpRandom;

public sealed partial class ScpItemScpRandomSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IRobustRandom _random = default!;

    private Dictionary<string, List<EntProtoId<ScpComponent>>> _pools = new();
    private Dictionary<string, float> _spawnChancesPool = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ScpItemScpRandomMarkComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundEnd);
    }

    private void OnMapInit(Entity<ScpItemScpRandomMarkComponent> ent, ref MapInitEvent args)
    {
        var entProtoId = MetaData(ent).EntityPrototype?.ID;

        if (entProtoId == null)
            return;

        if (!_pools.TryGetValue(entProtoId, out var pool))
        {
            pool = new(ent.Comp.ScpProtoIds);
            _pools.TryAdd(entProtoId, pool);
        }

        if (!_spawnChancesPool.TryGetValue(entProtoId, out var spawnChance))
        {
            spawnChance = ent.Comp.SpawnChances.Count > 0
                ? _random.Pick(ent.Comp.SpawnChances)
                : 1.0f;
            _spawnChancesPool.TryAdd(entProtoId, spawnChance);
        }

        if (pool.Count == 0)
        {
            QueueDel(ent);
            return;
        }

        var targetScpProtoId = _random.Pick(pool);
        pool.Remove(targetScpProtoId);

        if (!_random.Prob(spawnChance))
        {
            QueueDel(ent);
            return;
        }

        if (!ProtoMan.HasIndex(targetScpProtoId))
        {
            QueueDel(ent);
            return;
        }

        var coordinates = Transform(ent).Coordinates;
        TrySpawnPoster(ent, coordinates, targetScpProtoId);

        Spawn(targetScpProtoId, coordinates);
        QueueDel(ent);
    }

    private void TrySpawnPoster(
        Entity<ScpItemScpRandomMarkComponent> markEnt,
        EntityCoordinates origin,
        string scpProtoId)
    {
        var posterProtoId = new EntProtoId($"Poster{scpProtoId}");

        if (!ProtoMan.HasIndex(posterProtoId.Id))
            return;

        foreach (var entity in _lookup.GetEntitiesInRange(origin, markEnt.Comp.PosterSearchRange))
        {
            if (!HasComp<ScpItemScpRandomPosterMarkComponent>(entity))
                continue;

            Spawn(posterProtoId, Transform(entity).Coordinates);
            QueueDel(entity);
            break;
        }
    }

    private void OnRoundEnd(RoundRestartCleanupEvent args)
    {
        _pools.Clear();
        _spawnChancesPool.Clear();
    }
}
