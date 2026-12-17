# FastBindings on MAUI

Package: **FastBindings.MAUI**. In XAML:
```xml
xmlns:f="clr-namespace:FastBindings;assembly=FastBinding.MAUI"
```
Each feature below is covered by the repository's tests on MAUI (`FeatureTests` holds one test per feature).

## A first binding
```xml
<Label Text="{f:CommonBinding Title}" />
<Entry Text="{f:CommonBinding Name, Mode=TwoWay}" />
<Label Text="{f:CommonBinding Order.Customer.Name}" />   <!-- a path; a replaced object in the middle is followed -->
```
The view-model is the BindingContext and implements `INotifyPropertyChanged`; nothing else is needed for `CommonBinding`.

## FastBinding: no reflection at all
`FastBinding` reads through `IPropertyAccessor`, which the view-model implements:
```csharp
using FastBindings.Common;
using FastBindings.Interfaces;

// the simplest: cached accessors of every property
public class MainViewModel : CommonBaseViewModel<MainViewModel> { … }

// the fastest: answer by name yourself
public class MainViewModel : BaseViewModel
{
    public override object? GetProperty(string name) => name switch { nameof(Title) => Title, _ => null };
    public override void SetProperty(string name, object? value) { if (name == nameof(Title)) Title = (string?)value; }
}
```
```xml
<Label Text="{f:FastBinding Title}" />
```

## Modes
`Mode=` `Default` / `OneWay` (the view-model to the target), `TwoWay`, `OneTime` (read once), `OneWayToSource` (the target
to the view-model; it shows the view-model's value once when it starts).

## Converters
A converter is an object implementing `IForwardValueConverter` (and `IBackValueConverter` for two-way). It can be a
resource, or an object on the view-model chosen by name:
```csharp
public sealed class Prefix : IForwardValueConverter
{
    public object Convert(string? converterName, ConverterArgs args) => "> " + args.Values[0];
}

public class MainViewModel : CommonBaseViewModel<MainViewModel>, IForwardValueConverter
{
    public object Convert(string? converterName, ConverterArgs args) => converterName switch
    {
        "Join" => string.Join("+", args.Values),        // several sources arrive together
        "Upper" => (args.Values[0] as string)?.ToUpperInvariant() ?? "",
        _ => args.Values[0] ?? "",
    };
}
```
```xml
<Label Text="{f:CommonBinding Title, Converter={StaticResource Prefix}}" />
<Label Text="{f:CommonBinding Title, ConverterName=Upper}" />                    <!-- the DataContext converts -->
<Label Text="{f:CommonBinding Title, ConverterName=Upper, ConverterPath=Tools}" /> <!-- DataContext.Tools converts -->
```

## Several sources
Separate sources with `;`; they reach the converter together (without a converter only the first is used):
```xml
<Label Text="{f:CommonBinding 'FirstName;LastName', ConverterName=Join}" />
```

## Values and BackValues
Tables instead of a converter: what the target shows, and what a two-way binding writes back. They apply after the
converter; a value the table does not name passes as it is; `{x:Null}` maps null; a key written as text matches a value of
another type by its text (`Keys="True"` for a `bool`).
```xml
<ContentView.Resources>
  <f:ValueItemArrayExtension x:Key="StateText">
    <f:ValueItem Keys="Running" Value="Busy…" />
    <f:ValueItem Keys="Idle" Value="Ready" />
    <f:ValueItem Keys="{x:Null}" Value="Unknown" />
  </f:ValueItemArrayExtension>
  <f:ValueItemArrayExtension x:Key="ModeText">
    <f:ValueItem Keys="Auto" Value="automatic" />
  </f:ValueItemArrayExtension>
  <f:ValueItemArrayExtension x:Key="ModeBack">
    <f:ValueItem Keys="automatic" Value="Auto" />
  </f:ValueItemArrayExtension>
</ContentView.Resources>

<Label Text="{f:CommonBinding State, Values={StaticResource StateText}}" />
<Entry Text="{f:CommonBinding Mode, Mode=TwoWay, Values={StaticResource ModeText}, BackValues={StaticResource ModeBack}}" />
```
Rows added to the collection later count from the next value.

## TargetNullValue and FallbackValue
```xml
<Label Text="{f:CommonBinding Title, TargetNullValue=(untitled), FallbackValue=(no title)}" />
```
`FallbackValue` when the property throws, is not found or its converter fails; `TargetNullValue` when the value is null and
`Values` has no null row. `FallBackValue` is the older spelling and still works.

## Properties and events of controls as sources
```xml
<Entry x:Name="Search" />
<Label Text="{f:CommonBinding '$[[Search].Text]'}" />                   <!-- a control by its name -->
<Label Text="{f:CommonBinding '$[[CollectionView/1].Width]'}" />            <!-- an ancestor of that type, 1 level up -->
<Label Text="{f:CommonBinding 'Title;$[[this].Width]', ConverterName=Join}" />  <!-- mixed with the view-model -->
```
`$[[control].Property][path]` reads further into the value (`$[[this].Margin][Left]`). An event source has no value until its
event fires; its value is the event's arguments.

## Another DataContext
```xml
<Label Text="{f:CommonBinding Title, DataContextSource=CollectionView/1}" />   <!-- the DataContext of that ancestor -->
<Label Text="{f:CommonBinding Title, DataContextSource=Panel}" />        <!-- the DataContext of the control named Panel -->
```

## Async properties
`AsyncCommonBinding` and `AsyncFastBinding` await a `Task<T>` property (and an `IAsyncForwardValueConverter`):
```csharp
public Task<string> Report => LoadReportAsync();
```
```xml
<Label Text="{f:AsyncCommonBinding Report}" />
```

## One-way bindings: to properties, methods and subscribers
They sit in `AttachedOneWayBindings.Collections` and go one way, to a `Target`: a property, a method (`Name(`) or an
`ISubscriber<T>` or `IObserver<T>` property (`-Name-`). `Values`, `TargetNullValue` and `FallbackValue` work here too.
```xml
<Label x:Name="Status">
  <f:AttachedOneWayBindings.Collections>
    <f:OneWayBindingCollection>
      <f:OneWayCommonBinding Sources="State" Target="$[[this].Text]" Values="{StaticResource StateText}" />
      <f:OneWayCommonBinding Sources="$[[this].SizeChanged]" Target="ApplyHeight(" />
      <f:OneWayCommonBinding Sources="$[[this].Width]" Target="-WidthSubscriber-" />
    </f:OneWayBindingCollection>
  </f:AttachedOneWayBindings.Collections>
</Label>
```
```csharp
public void ApplyHeight(object? height) { … }          // a method target; or with no parameter, the event as a signal
public ISubscriber<object> WidthSubscriber { get; }   // OnNext with each value
```

## Notification filters: holding back an update
The view-model (or the object at `NotificationPath`) implements `INotificationFilter` and may stop an update either way:
```csharp
public void Notify(NotificationArgs args)
{
    if (args.Name == "Gate" && IsLoading)
        args.Handled = true;      // this update does not happen
}
```
```xml
<Label Text="{f:CommonBinding Title, NotificationName=Gate}" />
```

## CacheStrategy
`CacheStrategy=Simple`: several bindings of one property read it once per change.

## MAUI only
- The view-model is the `BindingContext`.
- `ValueItemArrayExtension` takes its rows directly (its content property is `Items`), as above.
- `$[[name].Property]` finds a control by its `x:Name`, also inside a `ContentView`.

## When something does not show
Set a logger: see [[Diagnostics|Diagnostics]].
