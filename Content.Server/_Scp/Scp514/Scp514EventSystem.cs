using Content.Shared.CombatMode.Pacification;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Content.Shared.GameTicking;

using Content.Server.StationEvents.Events;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Rules.Components;

using Robust.Shared.Enums;

using Robust.Server.Player;

namespace Content.Server._Scp.Scp514;

public sealed partial class Scp514EventSystem : StationEventSystem<Scp514EventComponent>
{
    [Dependency] private readonly IPlayerManager _playerManager = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawn);
        SubscribeLocalEvent<Scp514EventComponent, ComponentShutdown>(OnShutdown);
    }

    protected override void Started(EntityUid uid, Scp514EventComponent comp1, GameRuleComponent comp2, GameRuleStartedEvent args)
    {
        base.Started(uid, comp1, comp2, args);
        foreach (var session in _playerManager.Sessions)
        {
            if (session.Status != SessionStatus.InGame || session.AttachedEntity is not { } player)
                continue;

            if (!Exists(player))
                continue;

            if (!EnsureComp<PacifiedComponent>(player, out _))
                comp1.PacifiedEntity.Add(player);
        }
    }

    private void OnPlayerSpawn(PlayerSpawnCompleteEvent comp1)
    {
        var query = EntityQueryEnumerator<Scp514EventComponent, ActiveGameRuleComponent> ();
        while (query.MoveNext(out var uid, out var comp2, out _))
        {
            if (HasComp<EndedGameRuleComponent>(uid))
                continue;

            if (!EnsureComp<PacifiedComponent>(comp1.Mob, out _))
                comp2.PacifiedEntity.Add(comp1.Mob);
        }
    }

    private void RemoveComp(Scp514EventComponent comp)
    {
        foreach (var player in comp.PacifiedEntity)
            if (!TerminatingOrDeleted(player))
                RemComp<PacifiedComponent>(player);

        comp.PacifiedEntity.Clear();
    }

    private void OnShutdown(EntityUid uid, Scp514EventComponent comp1, ComponentShutdown comp2)
    {
        RemoveComp(comp1);
    }

    protected override void Ended(EntityUid uid, Scp514EventComponent comp1, GameRuleComponent comp2, GameRuleEndedEvent args)
    {
        base.Ended(uid, comp1, comp2, args);
        RemoveComp(comp1);
    }
}
