using ConnectHub.Database.Enums;

namespace ConnectHub.Application.Transports;

public interface ITransportHandlerRegistry
{
    ITransportHandler Resolve(TransportType transport);
}

public class TransportHandlerRegistry : ITransportHandlerRegistry
{
    private readonly Dictionary<TransportType, ITransportHandler> _map;

    public TransportHandlerRegistry(IEnumerable<ITransportHandler> handlers)
    {
        _map = handlers.ToDictionary(h => h.Transport);
    }

    public ITransportHandler Resolve(TransportType transport) =>
        _map.TryGetValue(transport, out var h)
            ? h
            : throw new NotSupportedException($"No transport handler registered for {transport}");
}
