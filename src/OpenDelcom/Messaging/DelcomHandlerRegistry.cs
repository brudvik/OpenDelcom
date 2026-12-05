using System.Collections.Concurrent;
using OpenDelcom.Handlers;

namespace OpenDelcom.Messaging;

/// <summary>
/// Maps command and query types to the handlers that execute them.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Default"/> contains handlers for every built-in command and query and is used by all
/// lights unless <see cref="DelcomOptions.Handlers"/> says otherwise. Registering a handler for a type
/// that already has one replaces it, so you can override built-in behavior.
/// </para>
/// <para>
/// The registry is thread-safe and uses no reflection, so it works with trimming and Native AOT.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed record PartyCommand : IDelcomCommand;
///
/// public sealed class PartyHandler : IDelcomCommandHandler&lt;PartyCommand&gt;
/// {
///     public void Handle(PartyCommand command, IDelcomDeviceContext device) =>
///         device.SendReport(DelcomProtocol.SetLeds(LightColors.All, LightColors.None));
/// }
///
/// DelcomHandlerRegistry.Default.Register(new PartyHandler());
/// light.Execute(new PartyCommand());
/// </code>
/// </example>
public sealed class DelcomHandlerRegistry
{
    private readonly ConcurrentDictionary<Type, Action<IDelcomCommand, IDelcomDeviceContext>> _commands = new();
    private readonly ConcurrentDictionary<Type, Func<object, IDelcomDeviceContext, object?>> _queries = new();

    /// <summary>Gets the shared registry with all built-in handlers.</summary>
    public static DelcomHandlerRegistry Default { get; } = CreateDefault();

    /// <summary>Creates an empty registry with no handlers.</summary>
    /// <returns>A new registry.</returns>
    public static DelcomHandlerRegistry CreateEmpty() => new();

    /// <summary>Creates a new registry with handlers for every built-in command and query.</summary>
    /// <returns>A new registry.</returns>
    public static DelcomHandlerRegistry CreateDefault()
    {
        var registry = new DelcomHandlerRegistry();
        BuiltInHandlers.RegisterAll(registry);
        return registry;
    }

    /// <summary>Registers (or replaces) the handler for a command type.</summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="handler">The handler.</param>
    /// <returns>This registry, for chaining.</returns>
    public DelcomHandlerRegistry Register<TCommand>(IDelcomCommandHandler<TCommand> handler)
        where TCommand : IDelcomCommand
    {
        ArgumentNullException.ThrowIfNull(handler);
        _commands[typeof(TCommand)] = (command, device) => handler.Handle((TCommand)command, device);
        return this;
    }

    /// <summary>Registers (or replaces) the handler for a query type.</summary>
    /// <typeparam name="TQuery">The query type.</typeparam>
    /// <typeparam name="TResult">The query result type.</typeparam>
    /// <param name="handler">The handler.</param>
    /// <returns>This registry, for chaining.</returns>
    public DelcomHandlerRegistry Register<TQuery, TResult>(IDelcomQueryHandler<TQuery, TResult> handler)
        where TQuery : IDelcomQuery<TResult>
    {
        ArgumentNullException.ThrowIfNull(handler);
        _queries[typeof(TQuery)] = (query, device) => handler.Handle((TQuery)query, device);
        return this;
    }

    /// <summary>Gets a value indicating whether a handler is registered for the given command or query type.</summary>
    /// <param name="messageType">The command or query type.</param>
    /// <returns><see langword="true"/> when a handler exists.</returns>
    public bool CanHandle(Type messageType) => _commands.ContainsKey(messageType) || _queries.ContainsKey(messageType);

    /// <summary>Executes a command with its registered handler.</summary>
    /// <param name="command">The command.</param>
    /// <param name="device">The device context.</param>
    /// <exception cref="InvalidOperationException">No handler is registered for the command type.</exception>
    internal void Dispatch(IDelcomCommand command, IDelcomDeviceContext device)
    {
        if (!_commands.TryGetValue(command.GetType(), out var handler))
        {
            throw new InvalidOperationException($"No handler is registered for the command {command.GetType().Name}.");
        }

        handler(command, device);
    }

    /// <summary>Answers a query with its registered handler.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="device">The device context.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="InvalidOperationException">No handler is registered for the query type.</exception>
    internal TResult Ask<TResult>(IDelcomQuery<TResult> query, IDelcomDeviceContext device)
    {
        if (!_queries.TryGetValue(query.GetType(), out var handler))
        {
            throw new InvalidOperationException($"No handler is registered for the query {query.GetType().Name}.");
        }

        return (TResult)handler(query, device)!;
    }
}
