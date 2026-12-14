# Pattern: deep link to a screen with `Param()`

**Status:** Reference Pattern (documentation). The 2022 formulas come from a
Power Fx training app; the recommended form below uses the `App.StartScreen`
property, which Microsoft recommends over navigation in `App.OnStart`.

## Problem

A link (from an e-mail, a model-driven form or another app) must open the
canvas app on a specific screen, instead of the home screen.

## Implementation in the source app (2022)

The app read a URL parameter and navigated from `App.OnStart`:

```powerfx
If(Value(Param("user")) = 1234, Navigate(Scr_SalesData_P), Navigate(Scr_AddColumn));
```

A second copy of the routing lived in the welcome screen's `OnVisible`:

```powerfx
Switch(Value(Param("user")), 1234, Navigate(Scr_SalesData_P), Navigate(Scr_Welcome));
```

`Param("name")` returns the value of `&name=` in the app URL as text, hence the
`Value()` conversion.

## Review notes and current form

- Microsoft recommends `App.StartScreen` instead of `Navigate` in
  `App.OnStart`, and recent apps no longer allow navigation in `OnStart` by
  default. `StartScreen` is declarative and does not delay the app start:

  ```powerfx
  // App.StartScreen
  Switch(
      Param("screen"),
      "sales", Scr_SalesData_P,
      "add", 'Scr_AddItemToSalesData(Forms)_P',
      Scr_Welcome
  )
  ```

- Route on an explicit screen key (`screen=sales`), not on a magic number in an
  unrelated parameter (`user=1234`): the URL then documents itself, and a user
  identifier is never used as a routing key.
- Keep one routing location. Duplicating it in `OnVisible` creates a
  navigation loop when the welcome screen is also the fallback.
- URL parameters are user-controlled input: validate them, and never rely on
  them for authorisation.
