using OpenDelcom.Transport;

namespace OpenDelcom.Messaging;

/// <summary>
/// Marker interface for a <em>command</em>: an immutable message that asks a light to change its state.
/// </summary>
/// <remarks>
/// <para>
/// OpenDelcom follows the CQRS pattern (Command Query Responsibility Segregation): commands change
/// state and return nothing, <see cref="IDelcomQuery{TResult}"/> queries read state and change nothing, and
/// every change is announced as a <see cref="Events.DelcomEvent"/> on <see cref="DelcomLight.Events"/>.
/// </para>
/// <para>
/// Execute a command with <see cref="DelcomLight.Execute"/> or <see cref="DelcomLight.ExecuteAsync"/>.
/// The built-in commands live in the <see cref="Commands"/> namespace. To add your own, implement this
/// interface and register an <see cref="IDelcomCommandHandler{TCommand}"/> in a <see cref="DelcomHandlerRegistry"/>.
/// </para>
/// </remarks>
public interface IDelcomCommand;

/// <summary>
/// Marker interface for a <em>query</em>: an immutable message that reads information from a light
/// without changing it.
/// </summary>
/// <typeparam name="TResult">The type of the answer.</typeparam>
/// <remarks>
/// Run a query with <see cref="DelcomLight.Query{TResult}"/> or <see cref="DelcomLight.QueryAsync{TResult}"/>.
/// The built-in queries live in the <see cref="Queries"/> namespace.
/// </remarks>
public interface IDelcomQuery<TResult>;

/// <summary>
/// Executes one type of command against a device.
/// </summary>
/// <typeparam name="TCommand">The command type this handler executes.</typeparam>
/// <remarks>
/// Handlers run while the light holds its exclusive lock, so they never run concurrently for the same device.
/// They must not call back into <see cref="DelcomLight"/>; use the <see cref="IDelcomDeviceContext"/> instead.
/// </remarks>
public interface IDelcomCommandHandler<in TCommand>
    where TCommand : IDelcomCommand
{
    /// <summary>Executes the command.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="device">Raw access to the device.</param>
    void Handle(TCommand command, IDelcomDeviceContext device);
}

/// <summary>
/// Answers one type of query by reading from a device.
/// </summary>
/// <typeparam name="TQuery">The query type this handler answers.</typeparam>
/// <typeparam name="TResult">The type of the answer.</typeparam>
/// <remarks>The same rules apply as for <see cref="IDelcomCommandHandler{TCommand}"/>.</remarks>
public interface IDelcomQueryHandler<in TQuery, out TResult>
    where TQuery : IDelcomQuery<TResult>
{
    /// <summary>Answers the query.</summary>
    /// <param name="query">The query to answer.</param>
    /// <param name="device">Raw access to the device.</param>
    /// <returns>The answer.</returns>
    TResult Handle(TQuery query, IDelcomDeviceContext device);
}

/// <summary>
/// Raw access to one device, given to command and query handlers.
/// </summary>
public interface IDelcomDeviceContext
{
    /// <summary>Gets the stable ID of the device (its firmware serial number, or its path when the serial cannot be read).</summary>
    string DeviceId { get; }

    /// <summary>Gets the HID collection of the device.</summary>
    HidDeviceInfo Device { get; }

    /// <summary>Sends a feature report. Build it with <see cref="Protocol.DelcomProtocol"/>.</summary>
    /// <param name="report">The report. Byte 0 is the major command.</param>
    void SendReport(ReadOnlySpan<byte> report);

    /// <summary>Reads a feature report.</summary>
    /// <param name="reportId">The report ID to request.</param>
    /// <param name="buffer">Receives the data. 16 bytes is always enough.</param>
    /// <returns>The number of bytes received.</returns>
    int ReadReport(byte reportId, Span<byte> buffer);
}
