namespace BimPlatform.Domain.ValueObjects;

public record ElementBoundingBox(
    double MinX, double MinY, double MinZ,
    double MaxX, double MaxY, double MaxZ);
