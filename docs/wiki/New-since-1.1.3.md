# New since 1.1.3

What the next release (1.2.0) adds and fixes. The full list is `CHANGES.md` in the repository; each feature has an example
on the [[Avalonia|Avalonia]], [[MAUI|MAUI]] and [[WPF|WPF]] pages.

## Values and BackValues: tables instead of a converter
A table of `ValueItem`s (`Keys` → `Value`) maps what the target shows; `BackValues` maps what a two-way binding writes
back. Usually a `ValueItemArrayExtension` resource:

```xml
<f:ValueItemArrayExtension x:Key="StateText">
  <f:ValueItemArrayExtension.Items>
    <f:ValueItem Keys="Running" Value="Busy…" />
    <f:ValueItem Keys="Idle" Value="Ready" />
    <f:ValueItem Keys="{x:Null}" Value="Unknown" />
  </f:ValueItemArrayExtension.Items>
</f:ValueItemArrayExtension>

<TextBlock Text="{f:CommonBinding State, Values={StaticResource StateText}}" />
```
- It applies **after** the converter, so a converter and a table can be combined.
- A value the table does not name passes as it is; `{x:Null}` as a key maps null.
- A key written as text matches a value of another type by its text: `Keys="True"` for a `bool`, `Keys="2"` for an `int`.
  For other key types write the key as that type (`Keys="{x:True}"`, `Keys="{x:Static …}"`).
- Rows added to the collection later count from the next value.
- On every binding: common, fast, async, and the one-way ones (`Values` only; they write nothing back).

## TargetNullValue and FallbackValue on every binding
```xml
<TextBlock Text="{f:CommonBinding Title, TargetNullValue=(untitled), FallbackValue=(no title)}" />
```
`FallbackValue` is shown when the view-model's property throws, cannot be found or its converter fails; `TargetNullValue`
when the value is null and `Values` has no null row. On Avalonia and WPF it was spelt `FallBackValue`; that still works.

## Diagnostics
Set a logger once and every problem a binding meets is reported with where the binding is written: see [[Diagnostics|Diagnostics]].

## Avalonia
- `BoolCommonBinding` binds `Classes.name`, which Avalonia's compiler otherwise refuses.
- Bindings and event bindings work inside a control template (a `ControlTheme`).
- `{f:CommonBinding .}` binds the DataContext itself; `DataContext="{f:CommonBinding Child}"` reads `Child` from the parent's
  DataContext, as Avalonia's own binding does.
- `DataContextSource=Type/n` finds ancestors of that type or of a type deriving from it.
- Values are converted as Avalonia converts them: an `int` into a `double` property, `FallbackValue=False` into a `bool`.
- `AsyncOneWayFastBinding`.
- Fewer allocations when bindings start.

## Fixed
- A binding given a `{StaticResource …}` (`Converter=`, `Values=`) wrote its value onto itself (Avalonia).
- A change made on a worker thread could hang the app: a one-way or async binding waited for the UI thread (Avalonia).
- An event source called its target with null when the binding started (Avalonia).
- Swapping the DataContext wrote the controls' cleared selections back into the view-models (Avalonia).
- `$[[name].Text]` on a MAUI `Entry` was not found, nor a named control inside a `ContentView`; on WPF a property a control
  declares again over its base type's threw.
- The MAUI package had no readme on nuget.org; the WPF packages showed the wrong one.

## Unchanged, worth knowing
`Mode=OneWayToSource` shows the view-model's value once when the binding starts (the platforms' own bindings leave the target
as it is); after that, only the target writes to the view-model.
