# Pattern: bulk edit in a gallery with change tracking

**Status:** Reference Pattern (documentation). Extracted from a cost-estimation
canvas app (2022) that saved edited rows of a SharePoint list. Control and
column names are the original ones; the app itself is not part of this
repository.

## Problem

Users edit several rows directly in a gallery and save them in one action.
Saving every row is slow and can overwrite concurrent changes to rows the user
did not touch; only modified rows should be written.

## Implementation in the source app

Each gallery row has inputs (`txt_FigureCostingItemName`,
`txt_FigureCostingItemQuantity`, `Dd_FigureCostingComplexity`, ...) and a
toggle, `tg_TechnicalChanges`, that marks the row as modified. The change
detection compares the stored values with the inputs of the row:

```powerfx
ThisItem.Quantity <> txt_FigureCostingItemQuantity.Text
    || ThisItem.Title <> txt_FigureCostingItemName.Text
    || ThisItem.Complexity.Value <> Dd_FigureCostingComplexity.SelectedText.Value
```

The save button writes only the flagged rows:

```powerfx
ForAll(
    Filter(
        vg_FCI.AllItems,
        tg_TechnicalChanges.Value = true
    ),
    Patch(
        'Figure Costing items',
        ThisRecord,
        {
            Title: txt_FigureCostingItemName.Text,
            Quantity: Value(txt_FigureCostingItemQuantity.Text),
            'Item MD Cost': Value(txt_FCManDay.Text),
            Measurement: dd_Measurement.SelectedText.Value,
            Complexity: Dd_FigureCostingComplexity.SelectedText.Value
        }
    )
)
```

Key points:

- `Gallery.AllItems` exposes the row-level controls, so the filter can read
  each row's toggle and the `Patch` can read each row's inputs.
- `ThisRecord` is the gallery item, i.e. the original data-source record, so
  `Patch` updates it instead of creating a new one.
- Text inputs are converted explicitly with `Value()` before being written to
  number columns.

## Limits and review notes

- `AllItems` only contains the rows the gallery has loaded. This is fine for
  editing what the user sees, but it is not a way to process a whole table.
- `ForAll` + `Patch` sends one write per row and does not stop at the first
  failure. Wrap the save in `IfError(...)` or check `Errors('Figure Costing items')`
  afterwards, and tell the user which rows failed (`Notify`).
- `Patch` also accepts a table of base records and a table of changes
  (`Patch(DataSource, BaseRecordsTable, ChangeRecordsTable)`), which expresses the
  bulk update as one call. Measure both forms against your data source before
  choosing.
- The comparison `ThisItem.Quantity <> txt_....Text` relies on implicit
  text/number coercion; comparing `Value(txt_....Text)` is more explicit.
- The original notes contained a second, one-line variant of the save formula
  with a copy-paste error (the `Measurement` column was written from the
  complexity drop-down) and an unbalanced parenthesis. It is deliberately not
  reproduced here.

## Related: list filter behind a toggle

The same app filters the project list only when a filter panel is shown:

```powerfx
If(
    ShowFilter,
    Filter(
        Projets,
        txt_ProjectNameFilter.Text in ThisRecord.Title
    ),
    Projets
)
```

See [conditional-filter.md](conditional-filter.md) for this pattern and its
delegation caveat.
