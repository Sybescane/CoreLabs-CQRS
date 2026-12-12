# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.2.0] - 2026-12-12

### Added

- `net11.0` target framework; the package now covers .NET 8, 9, 10 and 11. Tests run on all
  supported target frameworks.

### Changed

- Duplicate pipeline behavior registration (the same behavior type registered twice for the
  same pipeline kind, including via `CqrsOptions.AddOpenBehavior` or repeated
  `AddLoggingBehavior`/`AddMetricsBehavior` calls) now throws an `InvalidOperationException`
  at registration time instead of silently executing the behavior twice.

### Deprecated

- `AddLoggingBehavior(Type?, Type?, Type?)` and `AddMetricsBehavior(Type?, Type?, Type?)` —
  use the new parameterless overloads or `AddCqrs(options => options.AddOpenBehavior(...))`
  instead. The obsolete overloads keep working and will be removed in version 2.0.

## [1.1.1] - 2026-12-09

### Fixed

- No code changes; re-release to align the git tag and the package version (the `v1.1.1`
  tag initially pointed to the `1.1.0` package content and the push was skipped as a duplicate).

## [1.1.0] - 2026-12-09

### Added

- `CqrsOptions` for `AddCqrs`: assembly scanning (`RegisterHandlersFromAssembly` /
  `RegisterHandlersFromAssemblyContaining<T>`), configurable handler lifetime and
  `AddOpenBehavior` with behavior kind inference.
- Startup validation: `provider.ValidateCqrsHandlers()` reports requests without a handler
  or with more than one handler.
- Tracing behaviors (`AddTracingBehavior`) creating an `Activity` span per operation via
  `CqrsDiagnostics.ActivitySource` for OpenTelemetry integration.

## [1.0.0] - 2026-12-07

### Added

- `IDispatcher` with commands (`ICommand`, `ICommand<TResult>`) and queries (`IQuery<TResult>`).
- Handler interfaces `ICommandHandler`, `IQueryHandler` with scoped DI registration helpers.
- Pipeline behaviors for commands and queries, executing in registration order.
- Built-in logging behaviors (`AddLoggingBehavior`) and metrics behaviors (`AddMetricsBehavior`)
  with an `ICqrsMetrics` abstraction and a `System.Diagnostics.Metrics` based implementation.
- Duplicate handler registration validation.
- Cached runtime dispatch for non-generic overloads; generic overloads are trimming-friendly.
