using Content.Shared._Scp.Mobs.Components;
using Content.Shared.GameTicking;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Scp.ScpItemScpRandom;

public sealed partial class ScpItemScpRandomSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IRobustRandom _random = default!;

    private List<EntProtoId<ScpComponent>>? _scpProtoIds;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ScpItemScpRandomMarkComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundEnd);
    }

    private void OnMapInit(Entity<ScpItemScpRandomMarkComponent> ent, ref MapInitEvent args)
    {
        if (_scpProtoIds == null)
        {
            _scpProtoIds = ent.Comp.ScpProtoIds;
            ent.Comp.CurrentSpawnChance = _random.Pick(ent.Comp.SpawnChances);
        }

        var targetScpProtoId = _random.Pick(_scpProtoIds);
        var targetPosterProtoId = $"Poster{targetScpProtoId}";
        _scpProtoIds.Remove(targetScpProtoId);

        if (!ProtoMan.HasIndex(targetScpProtoId) ||
            !_random.Prob(ent.Comp.CurrentSpawnChance))
        {
            QueueDel(ent);
            return;
        }

        if (ProtoMan.HasIndex(targetPosterProtoId))
        {
            var lookup = _lookup.GetEntitiesInRange(ent, ent.Comp.PosterSearchRange);
            foreach (var entity in lookup)
            {
                if (!HasComp<ScpItemScpRandomPosterMarkComponent>(entity))
                    continue;

                Spawn(targetPosterProtoId, Transform(entity).Coordinates);
                QueueDel(entity);
                break;
            }
        }

        Spawn(targetScpProtoId, Transform(ent).Coordinates);
        QueueDel(ent);
    }

    private void OnRoundEnd(RoundRestartCleanupEvent args)
    {
        _scpProtoIds = null;
    }
}
