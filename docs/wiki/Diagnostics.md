# Diagnostics: what goes wrong in a binding

The same on Avalonia, MAUI and WPF. Set a logger before views load; every problem a binding meets is reported to it, with the binding's description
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

## In tests
A logger that fails the test makes every broken binding visible:
```csharp
public sealed class FailingLogger : FastBindings.Diagnostics.BindingLogger
{
    public List<BindingIssue> Issues { get; } = new();
    public override void Warning(BindingIssue issue) => Issues.Add(issue);
    public override void Error(BindingIssue issue) => Issues.Add(issue);
}
// set it before the view is created, assert Issues is empty after
```
