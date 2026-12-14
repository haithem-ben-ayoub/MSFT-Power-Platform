# Contributing

This is a personal reference repository maintained by a single author. Its
content is curated to stay consistent and reviewable, which drives the policy
below.

## Maintenance policy

| Topic | Policy |
| --- | --- |
| Issues | Welcome: bug reports, questions about a pattern, inaccuracies in the documentation. |
| Pull requests | External pull requests are not merged. Open an issue first; a valid finding is fixed by the maintainer, with credit in the commit message. |
| Support | Best effort, no service-level agreement. Nothing here is a supported product. |
| Maturity labels | Each component states its maturity (`Reference Pattern`, `Accelerator / Template`, `Utility`, `Work in Progress`). Labels are only raised when the evidence (tests, documented limitations) supports it. |

## Conventions used in this repository

- **Language**: technical English for code, comments, documentation and commits.
- **Commits**: [Conventional Commits](https://www.conventionalcommits.org/)
  (`feat:`, `fix:`, `refactor:`, `test:`, `ci:`, `docs:`, `chore:`).
- **Branches**: no direct commits to `main`; work happens on a branch and is
  merged through a pull request once CI passes.
- **Naming**: `kebab-case` for folders and documentation files;
  `PascalCase` for .NET projects and types.
- **Publisher prefix**: samples use the neutral `sample_` prefix. Never commit
  a prefix, table name, environment URL or identifier taken from a customer or
  employer environment.
- **No binaries**: third-party tools, managed solutions and `.msapp` packages
  are not committed. Link to the official source instead (see `tooling/`).

## Local checks

```bash
dotnet test src/plugins/PowerPlatform.Samples.Plugins.sln
npx markdownlint-cli2 "**/*.md"
bash .github/scripts/check-hygiene.sh
```
