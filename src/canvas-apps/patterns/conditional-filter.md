# Pattern: optional, multi-criteria gallery filter

**Status:** Reference Pattern (documentation). Extracted from a Power Fx
training app (2022) built on an in-memory collection (`SalesData`) and from a
cost-estimation app built on a SharePoint list. The apps themselves are not
part of this repository.

## Problem

A list screen needs filters that users can switch on and off, combining a
multi-select criterion (regions) with a free-text search (item name), without
duplicating the gallery or its `Items` formula.

## Implementation in the source apps

A boolean variable (`Showfilter`) toggles the filter panel. When it is off,
the gallery shows the whole source; when it is on, both criteria apply:

```powerfx
If(
    Showfilter,
    Filter(
        SalesData,
        (ThisRecord.Region in cmb_FilterRegions.SelectedItems)
            && (itxt_ItemFilter.Text in ThisRecord.Item)
    ),
    SalesData
)
```

- `ThisRecord.Region in cmb_FilterRegions.SelectedItems` is a membership test
  against the combo box selection (multi-select).
- `itxt_ItemFilter.Text in ThisRecord.Item` is a case-insensitive substring
  test; an empty search box matches every row.

## Limits and review notes

- **Delegation.** The source app filters a local collection, where delegation
  does not apply. Against Dataverse or SharePoint, substring `in` tests and
  membership tests against a control's selection are often not delegable:
  Power Apps then filters only the first rows returned (500 by default, 2,000
  at most), without error. Check the delegation warnings in Studio and prefer
  delegable forms such as `StartsWith(Title, txt_Search.Text)` for large tables.
- An empty multi-select returns no rows with the membership test. If "no
  selection" should mean "all regions", add
  `IsEmpty(cmb_FilterRegions.SelectedItems) ||` in front of the condition.
- Keeping the `If(...)` in a single `Items` formula avoids two galleries that
  drift apart, but the formula is re-evaluated whenever any referenced control
  changes: keep the source expression cheap.
