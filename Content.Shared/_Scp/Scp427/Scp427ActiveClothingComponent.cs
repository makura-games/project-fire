using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.GameStates;

namespace Content.Shared._Scp.Scp427;

[RegisterComponent]
[AutoGenerateComponentPause, AutoGenerateComponentState, NetworkedComponent]
public sealed partial class Scp427ActiveClothingComponent : Component
{
    /// <summary>
    /// The reagent(s) to be regenerated in the solution.
    /// </summary>
    [DataField(required: true)]
    public Solution Generated = default!;

    [DataField]
    public string? Solution;

    /// <summary>
    /// How long it takes to regenerate once.
    /// </summary>
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The time when the next regeneration will occur.
    /// </summary>
    [ViewVariables]
    [AutoPausedField, AutoNetworkedField]
    public TimeSpan NextRegenTime = TimeSpan.FromSeconds(0);

    public void ChangeGenerated(ReagentQuantity reagent)
    {
        Generated.RemoveAllSolution();
        Generated.AddReagent(reagent);
    }
}
