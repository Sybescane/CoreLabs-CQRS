# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
