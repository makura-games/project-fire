using System.Collections.Generic;

using Robust.Shared.Timing;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server._Scp.Scp514;

[RegisterComponent]
public sealed partial class Scp514EventComponent : Component
{
    public readonly HashSet<EntityUid> PacifiedEntity = new();
}
