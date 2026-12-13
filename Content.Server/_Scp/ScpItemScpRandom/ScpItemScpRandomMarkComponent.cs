
using Content.Shared._Scp.Mobs.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._Scp.ScpItemScpRandom;

[RegisterComponent]
public sealed partial class ScpItemScpRandomMarkComponent : Component
{
    [DataField(required: true)]
    public List<EntProtoId<ScpComponent>> ScpProtoIds = new();

    [DataField]
    public float PosterSearchRange = 5f;
}
