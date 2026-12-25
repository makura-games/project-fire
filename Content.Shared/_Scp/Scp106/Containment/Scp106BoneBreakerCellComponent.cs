using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Scp.Scp106.Containment;

/// <summary>
/// Компонент костоломки, которая восстанавливает условия содержания 106 при касании человеком.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class Scp106BoneBreakerCellComponent : Component
{
    [DataField]
    public DamageSpecifier Damage = new()
    {
        DamageDict = new()
        {
            {"Piercing", 20f },
			{"Cellular", 20f }
        }
    };
}
