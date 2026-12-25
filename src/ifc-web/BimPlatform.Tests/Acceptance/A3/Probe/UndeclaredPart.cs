using System.Reflection;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace BimPlatform.Tests.Acceptance.A3.Probe;

/// <summary>Gives MVC only <see cref="UndeclaredController"/> and no other type of the test project.</summary>
internal sealed class UndeclaredPart : ApplicationPart, IApplicationPartTypeProvider
{
    public override string Name => nameof(UndeclaredPart);

    public IEnumerable<TypeInfo> Types => [typeof(UndeclaredController).GetTypeInfo()];
}
