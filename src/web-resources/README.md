# Web resources

**Status:** Utility. No automated tests: the script depends on the
model-driven client API (`Xrm`) at runtime.

## `open-custom-page.js`

Opens a Custom Page as a centred dialog from a command on a model-driven form,
passes the current record to the page, and optionally refreshes a sub-grid
when the dialog closes. It replaces two project-specific drafts with one
function configured through command parameters.

| Command setting | Value |
| --- | --- |
| Library | the web resource holding `open-custom-page.js` |
| Function | `Sample.CustomPage.openAsDialog` |
| Parameter 1 | `PrimaryControl` |
| Parameter 2 | String: Custom Page logical name |
| Parameter 3 | String: dialog title |
| Parameter 4 | String, optional: sub-grid control name to refresh |

Inside the Custom Page, read the record with `Param("recordId")` and
`Param("entityName")`.

Behaviour:

- Refuses to open on an unsaved record (no id yet) and tells the user why.
- Strips the braces from the record id before passing it.
- Surfaces navigation errors with `Xrm.Navigation.openErrorDialog` instead of
  ignoring them.

## Local check

```bash
node --check src/web-resources/open-custom-page.js
```
