# Changes

All four packages share one version: FastBindings (Avalonia), FastBindings.MAUI, FastBindings.WPF_50 and FastBindings.WPF_45.
The release workflow takes the section "Next release" as the release's notes; once released, rename it to its version and
start a new one.

## Next release

- Packages go to nuget.org through Trusted Publishing (the nuget workflow): no NuGet API key is stored.
- `FastBindings` (Avalonia) and `FastBindings.MAUI` state their license (MIT) on nuget.org, as the WPF packages do.

## 1.2.0

### New
- **`Values` and `BackValues`** on every binding (from randoom13/FastBindings): tables of `ValueItem`s (`Keys`, `Value`),
  usually a `ValueItemArrayExtension` resource, that map what the target shows (after the converter) and what a two-way
  binding writes back. A `{x:Null}` key maps null; a key written as text matches a value of another type by its text
  (`Keys="True"` for a `bool`); rows added later count from the next value.
- **`TargetNullValue` and `FallbackValue` on every binding**, the one-way and async ones too. `FallbackValue` was spelt
  `FallBackValue` on Avalonia and WPF; that spelling still works. `TargetNullValue` applies when `Values` has no null row.
- **Diagnostics** on all four packages: `FastBindingsDiagnostics.Logger` takes a `BindingLogger` told of every problem a binding
  meets (19 kinds: a getter or setter that threw, a converter, a path not found, a value the target refused, …), with where the
  binding is written. Nothing is made without a logger.
- **Avalonia**: `BoolCommonBinding` for `Classes.name`; bindings and event bindings inside a control template; `'.'` binds the
  DataContext itself; `DataContextSource=Type/n` finds ancestors by base type; values converted as Avalonia's own binding
  converts them; `UnsetValue` and `DoNothing` as Avalonia means them; a method target may take no parameter.
- **Avalonia**: fewer allocations when bindings start (no expression compiles; one DataContextChanged handler per control).
- `AsyncOneWayFastBinding` for Avalonia (from randoom13/FastBindings).

### Fixed
- Avalonia: a binding given a `{StaticResource …}` (`Converter=`, `Values=`) wrote its value onto itself, not the control.
- Avalonia: a FastBinding inside a control template threw `InvalidCastException`; an event binding there was never connected.
- Avalonia: a change of a one-way or async binding made on a worker thread waited for the UI thread (a deadlock when the UI
  thread waited for that worker).
- Avalonia: an event source called its target with null when the binding started and on every DataContext change.
- Avalonia: a DataContext swap wrote the controls' cleared selections back into the view-models.
- Avalonia: an `int` into a `double` property, or a fallback written as text into a `bool`, was refused.
- Avalonia: a name the DataContext does not have showed "False" instead of the fallback.
- MAUI: `$[[name].Text]` on an `Entry` (and any property a control declares again over its base type's) was not found; a named
  control inside a `ContentView` was not found. WPF: the same redeclared property threw.
- `BackValues` (new in randoom13/FastBindings) mapped through `Values`, so it did nothing.
- Packages: FastBindings.MAUI had no readme; FastBindings.WPF_45 carried the repository's developer README and
  FastBindings.WPF_50 Avalonia's. Each now has its platform's readme with what is new.

### Kept as in 1.1.3
- `Mode=OneWayToSource` shows the view-model's value once when it starts (Avalonia's and WPF's own bindings leave the target
  as it is); later changes of the view-model do not reach the target.

## 1.1.3
The last release on nuget.org.
