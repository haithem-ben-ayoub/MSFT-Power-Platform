# Power Platform reference patterns

[![dotnet](https://github.com/haithem-ben-ayoub/MSFT-Power-Platform/actions/workflows/dotnet.yml/badge.svg)](https://github.com/haithem-ben-ayoub/MSFT-Power-Platform/actions/workflows/dotnet.yml)
[![docs](https://github.com/haithem-ben-ayoub/MSFT-Power-Platform/actions/workflows/docs.yml/badge.svg)](https://github.com/haithem-ben-ayoub/MSFT-Power-Platform/actions/workflows/docs.yml)
[![hygiene](https://github.com/haithem-ben-ayoub/MSFT-Power-Platform/actions/workflows/hygiene.yml/badge.svg)](https://github.com/haithem-ben-ayoub/MSFT-Power-Platform/actions/workflows/hygiene.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Reference patterns for Microsoft Power Platform, Dataverse and Dynamics 365
Customer Engagement: a tested Dataverse plugin, model-driven client scripting,
Power Fx patterns and integration notes, each documented with its design
rationale, trade-offs and limits.

## Scope

This repository **is**:

- a set of small, reviewable patterns taken from delivery work, rewritten
  without any customer or employer data;
- documentation of the architectural decisions behind them (see
  [docs/adr](docs/adr/)).

It **is not**:

- a product, a managed solution or a supported accelerator;
- a claim that a given version of this code runs in production. Each component
  states what has been verified and what has not.

## Components

| Component | Path | Maturity | Verified by |
| --- | --- | --- | --- |
| Composite-key uniqueness plugin (C#) | [src/plugins](src/plugins/) | Reference Pattern | 53 unit tests (net8.0 logic tests, net462 plugin tests); CI on Linux and Windows. Not tested against a live environment. |
| Custom Page launcher (JavaScript) | [src/web-resources](src/web-resources/) | Utility | Syntax check only. |
| Power Fx patterns (canvas apps) | [src/canvas-apps](src/canvas-apps/) | Reference Pattern (documentation) | Formulas quoted from the original apps, with review notes. |
| Customer Voice embedding and response mapping | [src/integrations/customer-voice](src/integrations/customer-voice/) | Reference Pattern (documentation, archived) | Documentation only. |
| Developer tooling set-up | [tooling](tooling/) | Utility | PowerShell parser check; not run in CI. |

Maturity labels are defined in [docs/README.md](docs/README.md#maturity-labels).

## Architecture

```mermaid
flowchart LR
    Form["Model-driven form"] --> WR["open-custom-page.js"] --> CP["Custom Page<br/>(Power Fx)"]
    Form -->|"Create / Update"| PL["CompositeKeyUniquenessPlugin<br/>stage 10 / 20"]
    PL --> T[("Dataverse table<br/>+ alternate key")]
    CP --> T
```

Details: [docs/architecture.md](docs/architecture.md) (solution view and plugin
pipeline) and [docs/alm-governance.md](docs/alm-governance.md) (ALM cycle,
solution segmentation, configuration rules).

## Architecture decisions

| ADR | Decision |
| --- | --- |
| [0001](docs/adr/0001-composite-uniqueness-alternate-key-plus-plugin.md) | Composite uniqueness: alternate key as the guarantee, plugin as the validation and UX layer. |
| [0002](docs/adr/0002-plugin-build-and-test-strategy.md) | Plugin built for net462 only; SDK-free logic; tests split by runtime. |
| [0003](docs/adr/0003-repository-artifact-policy.md) | No binaries, packaged apps or customer-derived material in the repository. |

## Getting started

Prerequisites: .NET 8 SDK. On Windows, `tooling/scripts/Install-PowerPlatformTooling.ps1`
also installs Git and the Power Platform CLI.

```bash
dotnet build src/plugins/PowerPlatform.Samples.Plugins.sln -c Release
dotnet test src/plugins/PowerPlatform.Samples.Plugins.Core.Tests -c Release
```

On Windows, `dotnet test src/plugins/PowerPlatform.Samples.Plugins.sln` also
runs the .NET Framework plugin tests. Registration steps are in
[src/plugins/README.md](src/plugins/README.md#deploy).

## Repository layout

```text
.
├── docs/                  architecture, ALM guide, ADRs
├── src/
│   ├── plugins/           Dataverse plugin, SDK-free core, unit tests
│   ├── web-resources/     model-driven form scripts
│   ├── canvas-apps/       Power Fx patterns (Markdown)
│   └── integrations/      integration patterns and samples
├── tooling/               curated tool list and set-up scripts
└── .github/               CI workflows, hygiene gate, Dependabot
```

The layout changed in December 2026: the former top-level folders
(`Microsoft Power Apps Canvas`, `MSFT D365 Packages to Get Things Done`, ...)
were removed or moved, and their binaries were deleted
([ADR-0003](docs/adr/0003-repository-artifact-policy.md)).

## Contributing, security and licence

- Maintenance policy and conventions: [CONTRIBUTING.md](CONTRIBUTING.md).
  Issues are welcome; external pull requests are not merged.
- Reporting a vulnerability or leaked data: [SECURITY.md](SECURITY.md).
- Licence: [MIT](LICENSE). Third-party tools referenced in `tooling/` keep their
  own licences.
