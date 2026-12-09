namespace CoreLabs.Cqrs;

internal sealed class CqrsRequestDescriptor(Type requestType, Type handlerServiceType)
{
    public Type RequestType { get; } = requestType;

    public Type HandlerServiceType { get; } = handlerServiceType;
}

internal sealed class CqrsRequestRegistry
{
    private readonly List<CqrsRequestDescriptor> _requests = [];

    public IReadOnlyList<CqrsRequestDescriptor> Requests => _requests;

    public void Add(Type requestType, Type handlerServiceType)
    {
        if (_requests.Any(request => request.HandlerServiceType == handlerServiceType))
            return;

        _requests.Add(new CqrsRequestDescriptor(requestType, handlerServiceType));
    }
}
