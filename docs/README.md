# Documentation

| Document | Content |
| --- | --- |
| [architecture.md](architecture.md) | How the components of this repository fit together in a model-driven solution, and how the uniqueness plugin runs in the Dataverse event pipeline. |
| [alm-governance.md](alm-governance.md) | Recommended ALM cycle, solution segmentation, configuration and naming rules for Power Platform projects. |
| [adr/](adr/) | Architecture decision records. |

## Maturity labels

Every component states one of these labels in its README. A label is only
raised when the evidence listed below exists.

| Label | Meaning | Minimum evidence |
| --- | --- | --- |
| Reference Pattern | A design worth reusing, explained with its trade-offs and limits. | Documented rationale; code compiles and has unit tests where there is code. |
| Accelerator / Template | A starting point meant to be copied into a project and adapted. | Reference Pattern evidence plus installation steps validated on a real environment. |
| Utility | A small, self-contained helper script or file. | Syntax-checked; behaviour described. |
| Work in Progress | Incomplete or not yet reviewed. | None. Do not reuse as-is. |

No component in this repository is currently labelled Accelerator / Template:
none has installation steps validated against a live environment.

## Architecture decision records

| ADR | Decision |
| --- | --- |
| [0001](adr/0001-composite-uniqueness-alternate-key-plus-plugin.md) | Enforce composite uniqueness with an alternate key; keep the plugin as a validation and UX layer. |
| [0002](adr/0002-plugin-build-and-test-strategy.md) | Build the plugin for net462 only, keep decision logic SDK-free, and split the tests by runtime. |
| [0003](adr/0003-repository-artifact-policy.md) | Do not store binaries, packaged apps or customer-derived material in the repository. |

New ADRs follow [adr/0000-template.md](adr/0000-template.md).
