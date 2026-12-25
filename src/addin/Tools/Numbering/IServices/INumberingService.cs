using System.Collections.Generic;
using TriviBIM.Addin.Tools.Numbering.Models;

namespace TriviBIM.Addin.Tools.Numbering.IServices
{
    public interface INumberingService
    {
        IReadOnlyList<NumberingTargetInfo> Targets { get; }

        /// <summary>The first target that has a selected element, or null.</summary>
        NumberingTargetInfo FindSelectedTarget();

        NumberingSource Load(NumberingTargetInfo target, NumberingScope scope);

        /// <summary>Writes all changes or none. <paramref name="error"/> tells why nothing was written.</summary>
        bool TryApply(NumberingTargetInfo target, NumberingPlan plan, out string error);
    }
}
