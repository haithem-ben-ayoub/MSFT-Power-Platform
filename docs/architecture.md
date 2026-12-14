# Architecture

This page shows how the components of the repository fit in a model-driven
solution on Dataverse. The components are independent samples; the diagram
shows where each one would sit, not a deployed system.

## Solution view

```mermaid
flowchart TB
    subgraph Client["Model-driven app (browser)"]
        Form["Main form"]
        Cmd["Command button"]
        WR["Web resource<br/>open-custom-page.js"]
        CP["Custom Page<br/>(canvas, Power Fx patterns)"]
        Form --> Cmd --> WR -->|"Xrm.Navigation.navigateTo"| CP
    end

    subgraph Dataverse
        Table[("sample_identificationcode<br/>alternate key: type + account")]
        Plugin["CompositeKeyUniquenessPlugin<br/>Create / Update, stage 10 or 20"]
        Notif[("appnotification<br/>optional")]
        Plugin -->|"existence query (SYSTEM)"| Table
        Plugin -.->|"outside transaction only"| Notif
    end

    Form -->|"Create / Update"| Plugin
    CP -->|"Patch / Filter"| Table
```

| Component | Folder | Status |
| --- | --- | --- |
| Uniqueness plugin | [`src/plugins`](../src/plugins/) | Reference Pattern |
| Custom Page launcher | [`src/web-resources`](../src/web-resources/) | Utility |
| Power Fx patterns | [`src/canvas-apps`](../src/canvas-apps/) | Reference Pattern (documentation) |
| Customer Voice embedding | [`src/integrations/customer-voice`](../src/integrations/customer-voice/) | Reference Pattern (documentation, archived) |
| Developer tooling | [`tooling`](../tooling/) | Utility |

## Plugin in the event pipeline

The uniqueness check runs before the main operation. Which stage to use is a
trade-off ([ADR-0001](adr/0001-composite-uniqueness-alternate-key-plus-plugin.md)):

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant API as Dataverse API
    participant PV as Stage 10 PreValidation
    participant PO as Stage 20 PreOperation
    participant DB as Database (unique index)

    User->>API: Create / Update
    API->>PV: outside the transaction (top-level call),<br/>before privilege checks
    Note over PV: Option A: check here.<br/>Cheap rejection, an in-app notification can persist.
    PV-->>User: InvalidPluginExecutionException (duplicate)
    API->>API: privilege checks, open transaction
    API->>PO: inside the transaction
    Note over PO: Option B: check here.<br/>Any write by the plugin is rolled back on rejection.
    PO-->>User: InvalidPluginExecutionException (duplicate)
    API->>DB: insert / update
    alt concurrent duplicate passed both checks
        DB-->>User: alternate key violation
    else
        DB-->>API: committed
    end
```

Two guarantees are layered: the plugin gives a clear, early, business-level
message for the common case, and the alternate key rejects the rare concurrent
duplicate that both checks let through.
