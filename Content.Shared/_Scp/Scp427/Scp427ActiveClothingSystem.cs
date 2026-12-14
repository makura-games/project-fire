using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Robust.Shared.Timing;

namespace Content.Shared._Scp.Scp427;

public sealed partial class Scp427ActiveClothingSystem : EntitySystem
{
    [Dependency] private SharedSolutionContainerSystem _solutionContainer = default!;
    [Dependency] private IGameTiming _timing = default!;

    private EntityQuery<SolutionComponent> _solutionQuery;
    private EntityQuery<SolutionManagerComponent> _solutionManagerQuery;

    public override void Initialize()
    {
        base.Initialize();

        _solutionQuery = GetEntityQuery<SolutionComponent>();
        _solutionManagerQuery = GetEntityQuery<SolutionManagerComponent>();

        SubscribeLocalEvent<Scp427ActiveClothingComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(Entity<Scp427ActiveClothingComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextRegenTime = _timing.CurTime + ent.Comp.Duration;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<Scp427ActiveClothingComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_timing.CurTime < comp.NextRegenTime)
                continue;

            comp.NextRegenTime = _timing.CurTime + comp.Duration;
            Dirty(uid, comp);

            TryAddToSolution(uid, comp);
            TryAddToSolutionManager(uid, comp);
        }
    }

    private void TryAddToSolution(EntityUid uid, Scp427ActiveClothingComponent comp)
    {
        if (!_solutionQuery.TryComp(uid, out var solution))
            return;

        if (comp.Solution == null ||
            solution.Id != comp.Solution)
            return;

        var amount = FixedPoint2.Min(solution!.Solution.AvailableVolume, comp.Generated.Volume);
        if (amount <= FixedPoint2.Zero)
            return;

        var generated = amount == comp.Generated.Volume
            ? comp.Generated
            : comp.Generated.Clone().SplitSolution(amount);

        _solutionContainer.TryAddSolution((uid, solution), generated);
    }

    private void TryAddToSolutionManager(EntityUid uid, Scp427ActiveClothingComponent comp)
    {
        if (comp.Solution == null ||
            !_solutionManagerQuery.TryComp(uid, out var solutionManager))
            return;

        if (!solutionManager.Solutions.TryGetValue(comp.Solution, out var solutionEnt) ||
            !_solutionQuery.TryComp(solutionEnt, out var solutionComp))
            return;

        var amount = FixedPoint2.Min(solutionComp.Solution.AvailableVolume, comp.Generated.Volume);
        if (amount <= FixedPoint2.Zero)
            return;

        var generated = amount == comp.Generated.Volume
            ? comp.Generated
            : comp.Generated.Clone().SplitSolution(amount);

        _solutionContainer.TryAddSolution(solutionEnt, generated);
    }
}
