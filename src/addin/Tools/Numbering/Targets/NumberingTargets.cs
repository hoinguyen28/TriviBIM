using System.Collections.Generic;
using TriviBIM.Addin.Tools.Numbering.IServices;

namespace TriviBIM.Addin.Tools.Numbering.Targets
{
    internal static class NumberingTargets
    {
        public static readonly IReadOnlyList<INumberingTarget> All =
            new INumberingTarget[] { new RoomTarget(), new DoorTarget(), new SheetTarget() };
    }
}
