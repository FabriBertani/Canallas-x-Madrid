namespace Canallas.Api.Domain;

/// <summary>Public map fields kept in the in-process pin snapshot. Storage paths are never copied.</summary>
public readonly record struct ApprovedPin(string Id, double Latitude, double Longitude, DateTime CreatedAtUtc);
