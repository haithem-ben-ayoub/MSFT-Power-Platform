# Dataverse plugins

**Status:** Reference Pattern. The plugin compiles for the Dataverse sandbox
(.NET Framework 4.6.2) and is covered by unit tests. It is **not** exercised
against a live Dataverse environment by CI, and no production use is claimed
for this version.

## `CompositeKeyUniquenessPlugin`

Rejects a `Create` or `Update` that would produce a second record with the
same combination of key columns, for example *type + account* on the sample
table `sample_identificationcode`.

It began as a single-purpose plugin written for a project. This version
generalises it (table and key columns come from the step configuration),
fixes the defects found during review and isolates the decision logic for
testing.

### Where it fits

A plugin is not the guarantee of uniqueness: two concurrent requests can both
pass the check. Pair it with a Dataverse **alternate key** on the same columns
(unique index, enforced for every API, import and integration) and use the
plugin for what the key cannot do: a clear business message, checks that run
early, and an optional in-app notification that links to the existing record.
The trade-offs are recorded in
[ADR-0001](../../docs/adr/0001-composite-uniqueness-alternate-key-plus-plugin.md).

```mermaid
flowchart LR
    R[Create / Update request] --> PV["PreValidation or PreOperation<br/>CompositeKeyUniquenessPlugin"]
    PV -->|duplicate found| X[InvalidPluginExecutionException]
    PV -->|no duplicate| DB[(Insert / update)]
    DB -->|concurrent duplicate| AK[Alternate key violation]
    DB --> OK[Committed]
```

### Behaviour

| Situation | Result |
| --- | --- |
| Message other than `Create`/`Update`, or another table | Ignored (traced). |
| Registered on stage 30/40 | Fails with a registration message: a post-operation check would find the record itself and block every save. |
| `Update` that does not change any key column | Skipped: the combination cannot change (also set the step's filtering attributes to the key columns). |
| `Update` of one key column | Target merged over the pre-image; the current record is excluded from the search. |
| `Update` of a key column without a pre-image | Fails with a registration message. |
| A key column is empty | Not checked (incomplete combination). |
| Duplicate found | `InvalidPluginExecutionException` (`OperationStatus.Failed`) with a business message. |
| Depth above the ceiling (default 8) | Skipped with a trace. |

Design notes:

- **Depth.** The guard is a ceiling (`maxDepth`, default 8), not `Depth > 1`.
  The plugin only reads, so it cannot trigger itself; stopping at depth 2
  would let duplicates created by another plugin, a synchronous workflow or a
  Custom API pass unchecked.
- **Query.** First matching row only, primary key column only, executed as
  SYSTEM so that records the calling user cannot read are still found. Nothing
  about the existing record is returned to the user beyond the fact that it
  exists, unless the notification is enabled.
- **In-app notification.** Off by default. When enabled, it is created only if
  the step runs outside the database transaction (`IsInTransaction == false`,
  typically PreValidation of a top-level request); inside the transaction, the
  write would be rolled back with the rejected operation, so the plugin traces
  the reason and does not try.
- **Stateless.** Configuration is parsed once in the constructor and never
  mutated; no per-request state is kept on the instance.

### Registration

| Step | Message | Stage | Mode | Image | Filtering attributes |
| --- | --- | --- | --- | --- | --- |
| 1 | `Create` | PreOperation (20) or PreValidation (10) | Synchronous | none | n/a |
| 2 | `Update` | Same stage as step 1 | Synchronous | Pre-image `PreImage` with the key columns | The key columns |

Choose **PreValidation** to reject before the transaction and before
privilege checks (cheaper, required for the notification), or
**PreOperation** to check inside the transaction. See ADR-0001.

Unsecure configuration (all properties optional; defaults shown):

```json
{
  "entityLogicalName": "sample_identificationcode",
  "primaryIdAttribute": "sample_identificationcodeid",
  "keyAttributes": ["sample_type", "sample_account"],
  "preImageAlias": "PreImage",
  "maxDepth": 8,
  "enableInAppNotification": false
}
```

Key values are compared after normalisation: lookups by id, choices by value,
money by amount, strings as-is (an empty string counts as empty).

## Projects

| Project | Target | Purpose |
| --- | --- | --- |
| `PowerPlatform.Samples.Plugins.Core` | netstandard2.0 | SDK-free decision logic (configuration, guard, key resolution, notification policy). |
| `PowerPlatform.Samples.Plugins` | net462 | The deployable plugin assembly. Compiles the Core sources in (linked files), because a classic plugin assembly cannot load side-by-side dependencies. |
| `PowerPlatform.Samples.Plugins.Core.Tests` | net8.0 | xUnit tests of the Core logic. Run on any OS. |
| `PowerPlatform.Samples.Plugins.Tests` | net462 | xUnit + NSubstitute tests of the plugin against the real `Microsoft.CrmSdk.CoreAssemblies` contracts. Run on Windows (CI), or locally under Mono. |

Why this split, and why FakeXrmEasy is not used:
[ADR-0002](../../docs/adr/0002-plugin-build-and-test-strategy.md).

## Build and test

Requires the .NET 8 SDK. The net462 projects compile on Linux and macOS
through `Microsoft.NETFramework.ReferenceAssemblies`.

```bash
dotnet build src/plugins/PowerPlatform.Samples.Plugins.sln -c Release
dotnet test src/plugins/PowerPlatform.Samples.Plugins.Core.Tests -c Release
```

On Windows, `dotnet test src/plugins/PowerPlatform.Samples.Plugins.sln`
runs both test projects. On Linux, the net462 tests can be run with Mono and
the xUnit console runner:

```bash
mono path/to/xunit.runner.console/tools/net462/xunit.console.exe \
  src/plugins/PowerPlatform.Samples.Plugins.Tests/bin/Release/net462/PowerPlatform.Samples.Plugins.Tests.dll
```

## Deploy

1. Generate a strong-name key once, next to the project file (it is ignored by
   Git): `sn -k PluginKey.snk` from a Visual Studio developer prompt. The
   project signs the assembly automatically when the file exists.
2. Build in Release and register `PowerPlatform.Samples.Plugins.dll` with the
   Plugin Registration Tool (`pac tool prt`), then add the two steps above.
3. Create the alternate key on the same columns. Index creation fails while
   duplicates exist: clean the data first.
4. Add the assembly and steps to your solution so that they travel through ALM
   like any other component.

## Limitations

- Not atomic without the alternate key (see above).
- Null combinations are not checked.
- The duplicate query is not covered by an integration test against Dataverse.
