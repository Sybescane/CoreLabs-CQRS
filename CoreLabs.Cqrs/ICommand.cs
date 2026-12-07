namespace CoreLabs.Cqrs;

/// <summary>
/// Marker interface for a command that produces no result.
/// </summary>
public interface ICommand { }

/// <summary>
/// Marker interface for a command that produces a result of type <typeparamref name="TResult"/>.
/// </summary>
public interface ICommand<TResult> { }
