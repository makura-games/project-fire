
using Content.Shared._Scp.Mobs.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._Scp.ScpItemScpRandom;

[RegisterComponent]
public sealed partial class ScpItemScpRandomMarkComponent : Component
{
    [ViewVariables(VVAccess.ReadOnly)]
    public float CurrentSpawnChance;

    [DataField(required: true)]
    public List<EntProtoId<ScpComponent>> ScpProtoIds = new();

    [DataField]
    public float PosterSearchRange = 5f;

    [DataField]
    public List<float> SpawnChances = new()
    {
        0.2f, 0.33f, 0.5f, 0.8f
    };
}
