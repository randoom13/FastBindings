
> FastBinding, AsyncFastBinding, CommonBinding, AsyncCommonBinding,
OneWayFastBinding, AsyncOneWayFastBinding, OneWayCommonBinding, AsyncOneWayCommonBinding

- Common - use cached tree expressions without implementing IAccessProperties
- Async - works asynchronously and can operate with Task<?> property.
- Fast - can not operate without implementing IAccessProperties
- OneWay - it works as described in one way, it is completely different from using other bindings 
and it allows binding to a property with a getter only. For this binding type it is possible to interact using
ISubscriber from ViewModel getter. Binding can proper handle this case with next condition: => Target="-Information.Desc-"

Example
```xml
<Label>
 <custom:AttachedOneWayCollection.Collections>
 <custom:OneWayBindinCollection>
 <OneWayCommonBinding Sources="$[[this].SizeChanged][EventArgs.NewSize.Height]" Target="ApplyHeight("/>
 </custom:OneWayBindinCollection>
 </custom:AttachedOneWayCollection.Collections>`
 </Label>`
```


NEW SINCE 1.1.3
---------------
- **`Values`** — a table of what the target shows for a value, instead of writing a converter. Keys and values are
  `ValueItem`s, usually in a `ValueItemArrayExtension` resource; a `{x:Null}` key maps null. It applies after the converter.
  A key written as text matches a value of another type by its text (`Keys="True"` for a `bool`, `Keys="2"` for an `int`);
  a value the table does not name passes as it is. Rows added to the collection later count from the next value.
- **`BackValues`** — the same for what a two-way (or `OneWayToSource`) binding writes back to the view-model.
- **`TargetNullValue`** and **`FallbackValue`** on every binding, the one-way ones too. `FallbackValue` is shown when the
  view-model's property throws or cannot be found; `TargetNullValue` when the value is null and `Values` has no null row.
  `FallBackValue`, the old spelling, still works.
- **Diagnostics** — set `FastBindingsDiagnostics.Logger` to be told of every problem a binding meets (section below).
- A change made on a worker thread never waits for the UI thread (a one-way or async binding could hang the app).
- An event source writes nothing until its event fires; a method target may take no parameter.
- **Bindings inside a control template** (a `ControlTheme`'s `Template`), event bindings there too.
- **`BoolCommonBinding`** for `Classes.name` (below).
- A converter or table given as `{StaticResource …}` works (it was written onto the binding itself).
- `'.'` binds the DataContext itself; `DataContext="{f:CommonBinding X}"` reads X from the parent's DataContext;
  `DataContextSource=Type/n` finds ancestors of that type or a type deriving from it.
- Values are converted as Avalonia's own binding converts them (an `int` into a `double`, a fallback written as text).

```xml
<UserControl.Resources>
  <f:ValueItemArrayExtension x:Key="StateText">
    <f:ValueItemArrayExtension.Items>
      <f:ValueItem Keys="Running" Value="Busy…" />
      <f:ValueItem Keys="Idle" Value="Ready" />
      <f:ValueItem Keys="{x:Null}" Value="Unknown" />
    </f:ValueItemArrayExtension.Items>
  </f:ValueItemArrayExtension>
</UserControl.Resources>
<TextBlock Text="{f:CommonBinding State, Values={StaticResource StateText}}" />
<TextBlock Text="{f:CommonBinding Title, TargetNullValue=(untitled), FallbackValue=(no title)}" />
```
```xml
<!-- two-way: what is typed goes back through BackValues -->
<TextBox Text="{f:CommonBinding Mode, Mode=TwoWay, Values={StaticResource ModeText}, BackValues={StaticResource ModeBack}}" />
```


IDEA

One of the bottlenecks where WPF application loses performance is in the bindings.
Unfortunatelly binding access to ViewModel properties through reflection. The existing
mechanism is a monolith that is closed for changes from outside. It can be improved
if access to ViewModel properties is done directly, for example, through some contract:
```xml
   interface IAccessProperties
  {
    object GetProperty(string name);
    void SetProperty(string name, object value);
  }
```

REQUIREMENTS (for -Fast-)
------------------------------------------------------------------------------------------------
To use new -Fast- we need to implement described contract in ViewModel.
Or use class CommonViewModel<T> as parent for ViewModel, if it is possible, or implement it like
it is done in CommonViewModel<T>. Under the hood CommonViewModel works with properties through a
 cached tree expression.

-----------
1) The most effective way
--
If you do not plan to implement IAccessProperties in the future, 
I recommend using -Common- Bindings. 
Under the hood, they use cached tree expressions that work in the same way as the code in 2-3 below.
```xml 
   using FastBindings.Common;
   public class MainWindowViewModelV2 : BaseViewModel
   {
       public override object? GetProperty(string propertyName)
       {
           switch (propertyName)
           {
              case nameof(Text):
                   return Text;
           }
           return null;
       }
       public override void SetProperty(string propertyName, object? value)
       {
          switch (propertyName)
           {
              case nameof(Text):
                   if (value?.GetType() == Text.GetType())
                       Text = (string)value;
                   break;
          }
     }
   }
```
--------
2) Simple and fast way
--
using FastBindings.Common;
public class MainWindowViewModel : CommonBaseViewModel<MainWindowViewModel>{ .....}
-----------
3) If the parent class already exists
--
```xml
using FastBindings.Common;
using FastBindings.Interfaces;
public class MainWindowViewModel  : <ParentClass>, IPropertyAccessor
{
    	private PropertyHolder<MainWindowViewModel> _holder;
    public MainWindowViewModel()
    {
        _holder = new PropertyHolder<MainWindowViewModel>();
    }
    public object? GetProperty(string propertyName)
    {
        return _holder.GetProperty(propertyName);
    }
    public void SetProperty(string propertyName, object? value)
    {
        _holder.SetProperty(propertyName, value);
    }
}
```
[Sources]
----------
Property Sources allows to use one or simultaneously few objects and devider between sources ;
It supports not only familiar same dot notation from ViewModels 
(Outgoing.Notification.Message), but framework properties and events.
P.S. Without forward or back converter target will be interact only with first source in list
P.S. NOW, FOR VIEW MODEL WITH FAMILIAR DOT NATION, THE USER CAN ALSO USE THE FOLLOWING FORMAT
 : < Outgoing.Notification.SetHeight( >, WHICH WILL ATTEMPT TO INVOKE METHOD SetHeight

Formats for framework classes in Sources:
```xml
$[[control_name].dependencyProperty(event)][optional] — control on the target level
$[[ancsestorType/ancestorsLevel].dependencyProperty(event)][optional] — parent control above target
$[[this].dependencyProperty(event)][optional] — target itself
```
p/s For event binding returns result as EventInfoArgs.
An event source has no value until its event fires: a binding whose sources are all events writes nothing when it starts or its
DataContext changes (it called its target with null as if the event had happened). A method target takes the value
(`Target="Noted("` → `Noted(object? args)`) or nothing (`Counted()`: the event as a signal); `DataContextSource="ViewType/1"`
sends an event in an item template to the view's own DataContext.

optional - An additional optional field that helps get/set values with using 
the same dot notation as for accessing ViewModel properties.
```xml
$[[this].Margin][Left]
```
[DataSourcePath]
------------------
By default for ViewModel we using DataSource from target element.
DataSourcePath property allows us to use DataSource from another place

Formats:
```xml
<control_name> (panel)- on the target level
<ancsestorType/ancestorsLevel>(ListBox/1)— parent control above
```

[Converter], [ConverterPath], [ConverterName]
------------------------------------------
Now converter can be both at StaticResources level (property Converter) and at ViewModel level
(ConverterPath), but not simultaneously at the same time.
Priority goes from staticResource level converter to ViewModel level converter.
And ViewModel level converter requires that converter has concrete name (property ConverterName).
User is not required to create simultaneously back and forward initialization.
P/S Using a converter guarantees that you can receive any exceptions that the ViewModel property might throw.
    [ConverterPath] formats see [DataSourcePath] formats

[CacheStrategy]
-----------------
Property CacheStrategy. It is option to improve efficiency during interaction with ViewModels.
None
Simple. If user uses few bindings from one ViewModel property(no long form),
during update this property it will be read only once


[Notification], [NotificationPath], [NotificationName]
------------------------------------------------------
NotificationFilter (from Source to Target, Target to Source)
Now it allows us to skip update from Source to Target, Target to Source.
[NotificationPath] - path to ViewModel with implemented INotificationFilter
For AsyncBinding we receive events not only before and after the update.

[FallbackValue]
--------------------
If the view-model's property throws (or is not found), the target shows this value instead (`FallbackValue=…`; the old
spelling `FallBackValue` still works).

[TargetNullValue]
--------------------
What the target shows when the value is null (and `Values` has no `{x:Null}` row).

[Values], [BackValues]
--------------------
Tables of `ValueItem`s (`Keys`, `Value`) the value goes through after the converter (Values) and on its way back to the
view-model (BackValues); see NEW SINCE 1.1.3 above.

Examples:
```xml
<TextBox Text="{custom:FastBinding Mod.MyProperty;MyProperty1;$[[RRR].ActualWidth], CacheStrategy=Simple,
          ConverterName=Test, ConverterPath=Mod}" />
                <TextBlock Text="{custom:FastBinding Mod.MyProperty;MyProperty2;$[[ListBox/1].ActualWidth], CacheStrategy=Simple,ConverterName=Test, ConverterPath=Mod}" />
<TextBox Text="{custom:AsyncFastBinding Mod.Test, NotificationName =UU, NotificationPath=Mod}" />
```

[BoolCommonBinding] — classes bound to a value
----------------------------------------------
Avalonia's XAML compiler takes only its own binding object or a constant `bool` on `Classes.name`; a `CommonBinding` there stops
the build (AVLN3000). `BoolCommonBinding` is a `CommonBinding` whose markup extension returns `bool`, so it is accepted, and it keeps
the class following its value:
```xml
<Border Classes.error="{f:BoolCommonBinding IsBlocking}" Classes.selected="{f:BoolCommonBinding Item.IsPicked}" />
```
Everything a `CommonBinding` takes works (DataContextSource, converters, `$[[...]]` sources, diagnostics). It is one-way; a null,
unset or failed value takes the class off. On an ordinary `bool` property it is an ordinary binding.

[Diagnostics] — what goes wrong in a binding
-----------------------------------------------
Set a logger before views load; every problem a binding meets is reported to it, with the binding's description
(the view's file, the target type and property, the binding's parameters as written):
```csharp
public sealed class MyBindingLogger : FastBindings.Diagnostics.BindingLogger
{
    public override void Warning(BindingIssue issue) => Console.WriteLine("binding warning: " + issue);
    public override void Error(BindingIssue issue) => Console.WriteLine("binding error: " + issue);
    // public override void Trace(BindingIssue issue) — fast paths that fell back to the general one, for tuning
}

FastBindingsDiagnostics.Logger = new MyBindingLogger();   // null (the default): nothing is described or reported
```
e.g. `GetterThrew · MainView.axaml · TextBlock.Text ← {CommonBinding Title} · element 'Header' · DataContext MainViewModel · InvalidOperationException: …`
Kinds (BindingIssueKind): errors GetterThrew, SetterThrew, ForwardConverterThrew, BackConverterThrew, TargetRefusedValue,
MethodTargetThrew, EventSourceFailed, AsyncSourceFaulted, NotificationFilterThrew, SourcesInvalid, UpdateFailed; warnings PathNotFound,
NoGetter, NoSetter, WriteBackTypeMismatch, ValueNotAssignable, AncestorNotFound (ParentNotFound on MAUI); trace FastPathUnavailable.
Equal declarations share one description (a row template is one, not one per row), and an issue is reported the 1st, 10th,
100th … time it recurs (`issue.Occurrences`). A logger is called on the thread the binding ran on, and an exception it
throws is dropped. A name that is not a property shows the binding's FallBackValue (it showed "False").
Not reported, as a platform binding takes them without complaint: a null in the middle of a path (the path has no value), no
value for a property that cannot hold null (Avalonia: it goes back to its default, as does a converter's `UnsetValue`;
`DoNothing` leaves it), and a name not found on the DataContext a control inherits before its own arrives — a name not found is
reported only if the control still has a DataContext of that type once the dispatcher has caught up and the control is shown.

#FIXED
It will work
```xml
<Label>
<Label.Background>
<SolidColorBrush Color={custom:CommonBinding Color}/>
</Label.Background>
</Label>
```