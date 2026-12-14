# ALM and governance guide

**Status:** Guidance. This page describes the practices that the components
of this repository assume. It is not an implemented pipeline: the repository
contains no Dataverse solution and no deployment workflow.

## Lifecycle

```mermaid
flowchart LR
    Dev["Dev environment<br/>unmanaged solution"] -->|"pac solution export<br/>+ unpack"| Git[("Git repository<br/>solution source")]
    Git -->|"pull request:<br/>build, unit tests,<br/>solution checker"| Build["Build<br/>pac solution pack<br/>(managed)"]
    Build --> Test["Test / UAT<br/>managed import"]
    Test -->|"approval"| Prod["Production<br/>managed import"]
    Prod -.->|"hotfix on a branch,<br/>never in Prod"| Dev
```

1. **Development** happens in a developer or shared Dev environment, inside
   an unmanaged solution with the project's publisher prefix.
2. **Source control**: the solution is exported and unpacked
   (`pac solution export`, `pac solution unpack`), and reviewed in pull
   requests like code. Plugins and web resources live next to it in source
   form.
3. **Build**: CI packs a **managed** solution from source, builds and tests
   plugin assemblies, and runs the solution checker.
4. **Release**: the same managed artifact is imported into Test then
   Production. Nobody customises Test or Production directly.

## Solution segmentation

Split by rate of change and by owner, not by "one solution per table":

| Solution | Typical content | Why separate |
| --- | --- | --- |
| Core | Tables, columns, relationships, alternate keys, global choices | Changes slowly; everything else depends on it. |
| Logic | Plugin assemblies and steps, Custom APIs, cloud flows, connection references, environment variables | Deployed more often; holds the environment-specific bindings. |
| Experience | Model-driven apps, forms, views, Custom Pages, canvas apps, web resources | Changes most often. |
| Security | Security roles, field security profiles | Reviewed by different people. |

Keep the number of solutions small: each additional solution adds dependency
management and deployment ordering.

## Configuration

- **Environment variables** for every value that differs per environment
  (URLs, ids, feature switches). No environment URL or record id in code or
  formulas.
- **Connection references** for every connector used by flows and canvas apps,
  so that connections are bound at import time.
- **Plugin step configuration** (unsecure JSON) for plugin behaviour, as in
  [`CompositeKeyUniquenessPlugin`](../src/plugins/README.md); secure
  configuration or Azure Key Vault (through environment variables of type
  *secret*) for secrets.

## Naming and governance rules

- One publisher per organisation with a short, neutral prefix. Samples in this
  repository use `sample_`.
- Business rules that must hold for every channel (API, import, integration)
  are enforced in Dataverse: alternate keys, plugins, column requirements, not
  only in app formulas.
- Data loss prevention (DLP) policies classify connectors per environment;
  production environments do not allow unreviewed custom connectors.
- Service principals (application users) own integrations and flows that run
  unattended, not personal accounts.
