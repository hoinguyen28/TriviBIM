using System.Text;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Infrastructure.IfcReading;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace BimPlatform.Infrastructure.Services;

public class XbimIfcParserService : IIfcParserService
{
    // Without these xBIM loses every text that names its alphabet.
    static XbimIfcParserService() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public Task<ParsedIfcData> ParseAsync(Stream file, CancellationToken ct = default) => Task.Run(() =>
    {
        using var repaired = new StepRepairStream(file);
        try
        {
            using var model = MemoryModel.OpenReadStep21(repaired);
            return Read(model, ct);
        }
        catch (Exception) when (repaired.FileError is not null)
        {
            throw repaired.FileError;
        }
    }, ct);

    private static ParsedIfcData Read(IModel model, CancellationToken ct)
    {
        var project = model.Instances.FirstOrDefault<IIfcProject>();
        var (site, building) = FindPlace(project);
        var storeys = new StoreyNames(model);
        var properties = new ElementProperties(model, new AssignedUnits(project));

        // Only the unfiltered list has the order of the file, on which the choice between repeated GlobalIds depends.
        var elements = new List<ParsedIfcElement>();
        foreach (var instance in model.Instances)
        {
            ct.ThrowIfCancellationRequested();
            if (instance is not IIfcProduct product || product is not (IIfcElement or IIfcSpace)) continue;

            elements.Add(new ParsedIfcElement(
                product.GlobalId.ToString() ?? "",
                product.Name?.ToString(),
                product.Description?.ToString(),
                product.GetType().Name.ToUpperInvariant(),
                (product as IIfcElement)?.Tag?.ToString(),
                (product as IIfcSpace)?.LongName?.ToString(),
                storeys.Of(product),
                BoundingBox: null,
                properties.Of(product)));
        }

        return new ParsedIfcData(
            model.SchemaVersion.ToString(), project?.Name?.ToString(), site?.Name?.ToString(), building?.Name?.ToString(), elements);
    }

    private static (IIfcSite? Site, IIfcBuilding? Building) FindPlace(IIfcProject? project)
    {
        var parts = PartsOf(project).ToList();
        var site = parts.OfType<IIfcSite>().FirstOrDefault();
        var building = (site is null ? parts : PartsOf(site)).OfType<IIfcBuilding>().FirstOrDefault();
        return (site, building);
    }

    private static IEnumerable<IIfcObjectDefinition> PartsOf(IIfcObjectDefinition? whole)
        => whole?.IsDecomposedBy.SelectMany(relation => relation.RelatedObjects) ?? [];
}
