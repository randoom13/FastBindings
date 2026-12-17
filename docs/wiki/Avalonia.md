# FastBindings on Avalonia

Package: **FastBindings**. In XAML:
```xml
xmlns:f="using:FastBindings"
```
Each feature below is covered by the repository's tests on Avalonia (`FeatureTests` holds one test per feature).

## A first binding
```xml
<TextBlock Text="{f:CommonBinding Title}" />
<TextBox Text="{f:CommonBinding Name, Mode=TwoWay}" />
<TextBlock Text="{f:CommonBinding Order.Customer.Name}" />   <!-- a path; a replaced object in the middle is followed -->
```
The view-model is the DataContext and implements `INotifyPropertyChanged`; nothing else is needed for `CommonBinding`.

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
<TextBlock Text="{f:FastBinding Title}" />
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
<TextBlock Text="{f:CommonBinding Title, Converter={StaticResource Prefix}}" />
<TextBlock Text="{f:CommonBinding Title, ConverterName=Upper}" />                    <!-- the DataContext converts -->
<TextBlock Text="{f:CommonBinding Title, ConverterName=Upper, ConverterPath=Tools}" /> <!-- DataContext.Tools converts -->
```

## Several sources
Separate sources with `;`; they reach the converter together (without a converter only the first is used):
```xml
<TextBlock Text="{f:CommonBinding 'FirstName;LastName', ConverterName=Join}" />
```

## Values and BackValues
Tables instead of a converter: what the target shows, and what a two-way binding writes back. They apply after the
converter; a value the table does not name passes as it is; `{x:Null}` maps null; a key written as text matches a value of
another type by its text (`Keys="True"` for a `bool`).
```xml
<UserControl.Resources>
  <f:ValueItemArrayExtension x:Key="StateText">
    <f:ValueItemArrayExtension.Items>
      <f:ValueItem Keys="Running" Value="Busy…" />
      <f:ValueItem Keys="Idle" Value="Ready" />
      <f:ValueItem Keys="{x:Null}" Value="Unknown" />
    </f:ValueItemArrayExtension.Items>
  </f:ValueItemArrayExtension>
  <f:ValueItemArrayExtension x:Key="ModeText">
    <f:ValueItemArrayExtension.Items>
      <f:ValueItem Keys="Auto" Value="automatic" />
    </f:ValueItemArrayExtension.Items>
  </f:ValueItemArrayExtension>
  <f:ValueItemArrayExtension x:Key="ModeBack">
    <f:ValueItemArrayExtension.Items>
      <f:ValueItem Keys="automatic" Value="Auto" />
    </f:ValueItemArrayExtension.Items>
  </f:ValueItemArrayExtension>
</UserControl.Resources>

<TextBlock Text="{f:CommonBinding State, Values={StaticResource StateText}}" />
<TextBox Text="{f:CommonBinding Mode, Mode=TwoWay, Values={StaticResource ModeText}, BackValues={StaticResource ModeBack}}" />
```
Rows added to the collection later count from the next value.

## TargetNullValue and FallbackValue
```xml
<TextBlock Text="{f:CommonBinding Title, TargetNullValue=(untitled), FallbackValue=(no title)}" />
```
`FallbackValue` when the property throws, is not found or its converter fails; `TargetNullValue` when the value is null and
`Values` has no null row. `FallBackValue` is the older spelling and still works.

## Properties and events of controls as sources
```xml
<TextBox x:Name="Search" />
<TextBlock Text="{f:CommonBinding '$[[Search].Text]'}" />                   <!-- a control by its name -->
<TextBlock Text="{f:CommonBinding '$[[ListBox/1].Bounds]'}" />            <!-- an ancestor of that type, 1 level up -->
<TextBlock Text="{f:CommonBinding 'Title;$[[this].Bounds]', ConverterName=Join}" />  <!-- mixed with the view-model -->
```
`$[[control].Property][path]` reads further into the value (`$[[this].Margin][Left]`). An event source has no value until its
event fires; its value is the event's arguments.

## Another DataContext
```xml
<TextBlock Text="{f:CommonBinding Title, DataContextSource=ListBox/1}" />   <!-- the DataContext of that ancestor -->
<TextBlock Text="{f:CommonBinding Title, DataContextSource=Panel}" />        <!-- the DataContext of the control named Panel -->
```

## Async properties
`AsyncCommonBinding` and `AsyncFastBinding` await a `Task<T>` property (and an `IAsyncForwardValueConverter`):
```csharp
public Task<string> Report => LoadReportAsync();
```
```xml
<TextBlock Text="{f:AsyncCommonBinding Report}" />
```

## One-way bindings: to properties, methods and subscribers
They sit in `AttachedOneWayBindings.Collections` and go one way, to a `Target`: a property, a method (`Name(`) or an
`ISubscriber<T>` or `IObserver<T>` property (`-Name-`). `Values`, `TargetNullValue` and `FallbackValue` work here too.
```xml
<TextBlock x:Name="Status">
  <f:AttachedOneWayBindings.Collections>
    <f:OneWayBindingCollection>
      <f:OneWayCommonBinding Sources="State" Target="$[[this].Text]" Values="{StaticResource StateText}" />
      <f:OneWayCommonBinding Sources="$[[this].SizeChanged][EventArgs.NewSize.Height]" Target="ApplyHeight(" />
      <f:OneWayCommonBinding Sources="$[[this].Bounds]" Target="-WidthSubscriber-" />
    </f:OneWayBindingCollection>
  </f:AttachedOneWayBindings.Collections>
</TextBlock>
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
<TextBlock Text="{f:CommonBinding Title, NotificationName=Gate}" />
```

## CacheStrategy
`CacheStrategy=Simple`: several bindings of one property read it once per change.

## Avalonia only

### Classes bound to a value: BoolCommonBinding
Avalonia's XAML compiler takes only its own binding or a constant `bool` on `Classes.name`; `BoolCommonBinding` is a
`CommonBinding` it accepts:
```xml
<Border Classes.error="{f:BoolCommonBinding HasError}" Classes.selected="{f:BoolCommonBinding Item.IsPicked}" />
```
One-way; null, unset or a failure takes the class off. Everything a `CommonBinding` takes works.

### Inside a control template
Bindings and event bindings work in a `ControlTheme`'s template as anywhere else:
```xml
<ControlTheme x:Key="{x:Type local:Card}" TargetType="local:Card">
  <Setter Property="Template">
    <ControlTemplate>
      <TextBlock Text="{f:CommonBinding Title}" />
    </ControlTemplate>
  </Setter>
</ControlTheme>
```

### The DataContext itself
`{f:CommonBinding .}` binds the DataContext itself; `DataContext="{f:CommonBinding Child}"` reads `Child` from the
parent's DataContext (as Avalonia's own binding does).

## When something does not show
Set a logger: see [[Diagnostics|Diagnostics]].
