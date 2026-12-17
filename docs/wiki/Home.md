# FastBindings

Bindings for **Avalonia**, **.NET MAUI** and **WPF** that read view-models through cached compiled accessors (or an
`IPropertyAccessor` you write) instead of reflection, with sources the platforms' own bindings do not have: several
properties at once, properties and events of other controls, methods as targets, notification filters and async
properties.

| Package | Platform | XAML namespace |
|---|---|---|
| `FastBindings` | Avalonia 11 / 12 | `xmlns:f="using:FastBindings"` |
| `FastBindings.MAUI` | .NET MAUI 8 | `xmlns:f="clr-namespace:FastBindings;assembly=FastBinding.MAUI"` |
| `FastBindings.WPF_50` | WPF on .NET 5 and later | `xmlns:f="clr-namespace:FastBindings;assembly=FastBinding.Net5"` |
| `FastBindings.WPF_45` | WPF on .NET Framework 4.5 and later | `xmlns:f="clr-namespace:FastBindings;assembly=FastBinding.Net4.5"` |

All four have one version and the same features, except where a page says otherwise.

## Pages
- [[New since 1.1.3|New-since-1.1.3]]: what the next release adds and fixes.
- [[Avalonia|Avalonia]], [[MAUI|MAUI]], [[WPF|WPF]]: every feature with an example on that platform.
- [[Diagnostics|Diagnostics]]: finding out what goes wrong in a binding.
- [[1.1.3|1.1.3]]: the page of the last release.

## Which binding
| | reads the view-model through | value |
|---|---|---|
| `CommonBinding` | cached compiled accessors (any view-model) | as it is |
| `FastBinding` | `IPropertyAccessor` you implement | as it is |
| `AsyncCommonBinding`, `AsyncFastBinding` | as above | awaited when it is a `Task<T>` |
| `OneWayCommonBinding`, `OneWayFastBinding`, `AsyncOneWay…` | as above, in `AttachedOneWayBindings.Collections` | one way, to a property, a method or an `ISubscriber` |
| `BoolCommonBinding` (Avalonia) | as `CommonBinding` | onto `Classes.name` |

Start with `CommonBinding`: it needs nothing from the view-model but `INotifyPropertyChanged`.
