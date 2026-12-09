using System.Diagnostics;

namespace CoreLabs.Cqrs;

/// <summary>
/// Diagnostic primitives of CoreLabs.Cqrs: the <see cref="System.Diagnostics.ActivitySource"/>
/// used by the tracing behaviors.
/// </summary>
public static class CqrsDiagnostics
{
    /// <summary>
    /// Name of the <see cref="System.Diagnostics.ActivitySource"/> used by the tracing behaviors.
    /// </summary>
    public const string ActivitySourceName = "CoreLabs.Cqrs";

    /// <summary>
    /// Activity source for CQRS operation spans. Subscribe with
    /// <c>builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource(CqrsDiagnostics.ActivitySourceName))</c>.
    /// </summary>
    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);

    internal static Activity? StartActivity(CqrsOperationKind kind, Type operationType, Type? resultType)
    {
        var activity = ActivitySource.StartActivity($"{kind} {operationType.Name}");

        if (activity is null)
            return null;

        activity.SetTag("cqrs.kind", kind.ToString());
        activity.SetTag("cqrs.operation", operationType.Name);

        if (resultType is not null)
            activity.SetTag("cqrs.result", resultType.Name);

        return activity;
    }

    internal static void RecordError(Activity? activity, Exception exception)
    {
        if (activity is null)
            return;

        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.AddEvent(new ActivityEvent(
            "exception",
            tags: new ActivityTagsCollection
            {
                ["exception.type"] = exception.GetType().FullName,
                ["exception.message"] = exception.Message,
                ["exception.stacktrace"] = exception.ToString()
            }));
    }
}
