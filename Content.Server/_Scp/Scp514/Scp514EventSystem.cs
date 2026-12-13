using Robust.Server.Player;

namespace Content.Server._Scp.Scp514;

public sealed class Scp514EventSystem : EntitySystem
{
    [Dependency] private IPlayerManager _playerManager = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<Scp514EventComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<Scp514EventComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(EntityUid uid, Scp514EventComponent comp1, ComponentStartup comp2)
    {
        foreach (var session in _playerManager.Sessions)
        {
            if (!session.IsAlive || session.AttachedEntity is not { } player)
                continue;

            if (EnsureComp<PacifiedComponent>(player, out _))
                comp1.PacifiedEntity.Add(player);
        }
    }

    private void OnShutdown(EntityUid uid, Scp514EventComponent comp1, ComponentShutdown comp2)
    {
        foreach (var player in comp1.PacifiedEntity)
            if (Alive(player))
                RemComp<PacifiedComponent>(player);

        comp1.PacifiedEntity.Clear();
    }
}
