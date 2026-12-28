using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>Finds the storey of an element or room through what contains it and what it is a part of.</summary>
public class StoreyNames
{
    private readonly Dictionary<int, IPersistEntity> _containers = [];
    private readonly Dictionary<int, IPersistEntity> _wholes = [];

    public StoreyNames(IModel model)
    {
        foreach (var relation in model.Instances.OfType<IIfcRelContainedInSpatialStructure>())
            foreach (var element in relation.RelatedElements)
                if (relation.RelatingStructure is { } container) _containers.TryAdd(element.EntityLabel, container);

        foreach (var relation in model.Instances.OfType<IIfcRelAggregates>())
            foreach (var part in relation.RelatedObjects)
                if (relation.RelatingObject is { } whole) _wholes.TryAdd(part.EntityLabel, whole);
    }

    // Parts can form a circle in a bad file.
    public string? Of(IPersistEntity item)
    {
        var visited = new HashSet<int>();
        var open = new Stack<IPersistEntity>([item]);
        while (open.TryPop(out var current))
        {
            if (current is IIfcBuildingStorey storey) return storey.Name?.ToString();
            if (!visited.Add(current.EntityLabel)) continue;
            if (_wholes.TryGetValue(current.EntityLabel, out var whole)) open.Push(whole);
            if (_containers.TryGetValue(current.EntityLabel, out var container)) open.Push(container);
        }
        return null;
    }
}
