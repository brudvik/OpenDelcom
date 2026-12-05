using OpenDelcom.Messaging;

namespace OpenDelcom.Queries;

/// <summary>Reads the current state of the device's ports: LEDs, flash mode and push button.</summary>
public sealed record GetPortStateQuery : IDelcomQuery<PortState>
{
    /// <summary>Gets a shared instance. The query has no parameters.</summary>
    public static GetPortStateQuery Instance { get; } = new();
}

/// <summary>Reads the serial number, firmware version and firmware date.</summary>
public sealed record GetFirmwareInfoQuery : IDelcomQuery<FirmwareInfo>
{
    /// <summary>Gets a shared instance. The query has no parameters.</summary>
    public static GetFirmwareInfoQuery Instance { get; } = new();
}

/// <summary>Reads a raw feature report, for device reports that have no dedicated query type.</summary>
/// <param name="ReportId">The report ID to request.</param>
public sealed record ReadReportQuery(byte ReportId) : IDelcomQuery<byte[]>;
