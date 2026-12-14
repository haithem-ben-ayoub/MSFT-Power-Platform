# Tooling

**Status:** Utility. This page replaces the third-party packages that used to
be stored in the repository (see
[ADR-0003](../docs/adr/0003-repository-artifact-policy.md)). Download tools
from their official sources so that you get current, signed releases under
their own licences.

## Set-up script

[`scripts/Install-PowerPlatformTooling.ps1`](scripts/Install-PowerPlatformTooling.ps1)
(Windows) installs the .NET 8 SDK, Git and optionally VS Code with winget,
then the Power Platform CLI as a .NET global tool:

```powershell
.\tooling\scripts\Install-PowerPlatformTooling.ps1 -IncludeEditor
```

[`scripts/Get-SdkToolsFromNuGet.ps1`](scripts/Get-SdkToolsFromNuGet.ps1) is
the legacy alternative that downloads the SDK desktop tools from NuGet; use it
only where the CLI cannot be installed.

Neither script is executed in CI. Both are parsed with the PowerShell parser
during review.

## Curated tools

| Tool | Use | Official source |
| --- | --- | --- |
| Power Platform CLI (`pac`) | Authentication, solution export/unpack/pack/import, plugin push, launching the desktop tools | [Microsoft Learn: Power Platform CLI](https://learn.microsoft.com/power-platform/developer/cli/introduction) |
| Plugin Registration Tool | Register assemblies, steps and images | `pac tool prt` ([Microsoft Learn: Dataverse tools](https://learn.microsoft.com/power-apps/developer/data-platform/download-tools-nuget)) |
| Configuration Migration tool | Move reference data between environments | `pac tool cmt` |
| Package Deployer | Deploy packages of solutions and data | `pac tool pd` |
| XrmToolBox | Community tool host (metadata browser, FetchXML builder, bulk tools) | [xrmtoolbox.com](https://www.xrmtoolbox.com/) |
| Dataverse REST Builder | Build and test Web API requests | [GitHub: GuidoPreite/DRB](https://github.com/GuidoPreite/DRB) |
| Ribbon Workbench | Classic ribbon customisation; prefer the modern command designer for new commands | [develop1.net](https://www.develop1.net/public/rwb/ribbonworkbench.aspx) |

Community tools are maintained by their authors, not by Microsoft. Review their
licences and your organisation's policy before installing them on machines
that connect to production environments.
