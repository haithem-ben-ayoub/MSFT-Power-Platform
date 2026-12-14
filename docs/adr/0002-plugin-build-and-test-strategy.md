# ADR-0002: Build the plugin for net462 only and split tests by runtime

- **Status:** Accepted
- **Date:** 2026-12-14

## Context

The original plugin project targeted `net6.0`. Dataverse runs classic plugin
assemblies in a sandbox based on **.NET Framework 4.6.2**, so that assembly
could not be registered. The project had no tests, and the build must run
both on Windows workstations and on Linux CI runners.

Constraints:

- A classic plugin assembly is uploaded alone: other assemblies next to it are
  not loaded. (Plugin packages lift this restriction, at the cost of a
  NuGet-based deployment model.)
- The Dataverse SDK contracts for the sandbox are
  `Microsoft.CrmSdk.CoreAssemblies`, a .NET Framework package.
- .NET Framework is not available on Linux.
- FakeXrmEasy, the usual Dataverse test framework, requires a commercial
  licence for commercial use from version 2 onward.

## Decision

1. **`PowerPlatform.Samples.Plugins` targets `net462` only**, references
   `Microsoft.CrmSdk.CoreAssemblies`, and compiles on any OS through
   `Microsoft.NETFramework.ReferenceAssemblies`. It is strong-named when a
   local `PluginKey.snk` exists (never committed).
2. **Decision logic lives in `PowerPlatform.Samples.Plugins.Core`**
   (`netstandard2.0`, no package dependency): configuration parsing, execution
   guard, composite-key resolution, notification policy. The plugin project
   **compiles these sources in** as linked files instead of referencing the
   assembly, so a single DLL is deployed.
3. **Tests are split by runtime:**
   - `PowerPlatform.Samples.Plugins.Core.Tests` (`net8.0`, xUnit) tests the
     pure logic and runs everywhere, including the Ubuntu CI job;
   - `PowerPlatform.Samples.Plugins.Tests` (`net462`, xUnit + NSubstitute)
     tests the `IPlugin` orchestration against the real SDK contracts, with a
     hand-built execution context and an in-memory query evaluator. It runs in
     a `windows-latest` CI job (and can run locally under Mono).
4. Both C# projects use C# 7.3, the default for net462, so that the same
   sources compile unchanged for both targets.

## Alternatives considered

| Option | Why not chosen |
| --- | --- |
| Multi-target the plugin `net462;net8.0` with `Microsoft.PowerPlatform.Dataverse.Client` for tests | The test build would use a different SDK assembly than the sandbox, so the tests would not exercise the deployed contracts. |
| Reference the Core assembly and deploy as a plugin package | Valid, but it adds NuGet packaging and a different registration model for a single small dependency. Reconsider if shared libraries grow. |
| Merge assemblies (ILMerge / ILRepack) | Not supported by Microsoft for plugin assemblies. |
| FakeXrmEasy v1 (MIT) | Legacy line targeting .NET Framework only; it adds little over the hand-built context for a single plugin and would not help the Linux test run. |
| FakeXrmEasy v2+ | Licence terms not suitable for a public reference repository meant for reuse. |

## Consequences

- Business rules are testable in milliseconds without any Dataverse mock.
- The orchestration tests need Windows (or Mono); CI covers them with a
  second job.
- The in-memory query evaluator only understands the `Equal`/`NotEqual`
  conditions the plugin builds; it is not a general Dataverse emulator, and
  the query is not tested against a real environment.
- New plugin code must stay C# 7.3-compatible.
