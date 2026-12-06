using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Shared._Scp.Scp4449;

public sealed class Scp4449System : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MeleeWeaponComponent, GetMeleeAttackRateEvent>(OnWeaponGetAttackRate);
        SubscribeLocalEvent<MeleeWeaponComponent, GetMeleeDamageEvent>(OnWeaponGetDamage);
    }

    private void OnWeaponGetAttackRate(Entity<MeleeWeaponComponent> weapon, ref GetMeleeAttackRateEvent args)
    {
        var holder = Transform(weapon).ParentUid;

        if (weapon.Owner == holder)
            return;

        if (TryComp<Scp4449Component>(holder, out var scp))
        {
            args.Rate *= scp.AttackRateMultiplier;
        }
    }

    private void OnWeaponGetDamage(Entity<MeleeWeaponComponent> weapon, ref GetMeleeDamageEvent args)
    {
        var holder = Transform(weapon).ParentUid;

        if (weapon.Owner == holder)
            return;

        if (TryComp<Scp4449Component>(holder, out var scp))
        {
            args.Damage *= scp.DamageMultiplier;
        }
    }
}
