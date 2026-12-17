using FastBindings.Diagnostics;
using FastBindings.Helpers;
using FastBindings.Interfaces;
using FastBindings.StateManagerObjects;
using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace FastBindings.BindingManagers
{
    internal class BindingUpdateManager<T>
    {
        public BindingUpdateManager(IViewModelTreeHelper<T> treeHelper, BindingValueArg arg)
        {
            _treeHelper = treeHelper;
            _arg = arg;
            _convertersProxy = new ConvertersProxy<T>(_treeHelper);
            _notificationProxy = new NotificationProxy<INotificationFilter, T>(_treeHelper);
        }
        private readonly BindingValueArg _arg;
        private readonly IViewModelTreeHelper<T> _treeHelper;

        private ISourceStateManager[] _sourceStateManagers = new ISourceStateManager[0];
        private readonly ConvertersProxy<T> _convertersProxy;
        private readonly NotificationProxy<INotificationFilter, T> _notificationProxy;
        private readonly WeakReference _targetPropertyRef = new WeakReference(null);
        private readonly WeakReference _targetObjectRef = new WeakReference(null);

        public string Sources { get; set; } = string.Empty;

        /// <summary>What this binding reports its problems as (null while no logger is set).</summary>
        internal BindingDescription? Description { get; set; }

        public string? NotificationPath
        {
            get => _notificationProxy.NotificationPath;
            set => _notificationProxy.NotificationPath = value;
        }

        public string? NotificationName
        {
            get => _notificationProxy.NotificationName;
            set => _notificationProxy.NotificationName = value;
        }

        public INotificationFilter? Notification
        {
            get => _notificationProxy.Notification;
            set => _notificationProxy.Notification = value;
        }

        public string? DataContextSource
        {
            get => _dataContextParams.DataContextSource;
            set => _dataContextParams.DataContextSource = value;
        }

        public string? ConverterPath
        {
            get => _convertersProxy.ConverterPath;
            set => _convertersProxy.ConverterPath = value;
        }

        public string? ConverterName
        {
            get => _convertersProxy.ConverterName;
            set => _convertersProxy.ConverterName = value;
        }

        public IValueConverterBase? Converter
        {
            get => _convertersProxy.Converter;
            set => _convertersProxy.Converter = value;
        }

        public object? TargetNullValue => _arg.TargetNullValue;
        public object? FallBackValue => _arg.FallBackValue;

        private bool _updatingTarget = false;
        private bool _updatingSource = false;

        public BindingMode Mode { get; set; }

        private DataContextParams _dataContextParams = new DataContextParams();

        public bool CanSubscribeOnDataContext(DependencyObject targetObject) 
        {
            var targetContextObject = _dataContextParams.GetDataContextTarget(targetObject);
            return VisualTreeHelperEx.CanSubscribeOnDataContext(targetContextObject);
        }

        public object? GetDefaultValue(DependencyProperty targetProperty) 
        {
            return TargetNullValue ?? targetProperty.DefaultMetadata.DefaultValue;
        }

        public void InitializeAndRefresh(DependencyObject targetObject, DependencyProperty targetProperty, CacheStrategy cacheStrategy,
            DependencyObject? dataContextObj)
        {
            _dataContextParams.AnchorObject = dataContextObj;
            var value = Initialize(targetObject, targetProperty,  cacheStrategy);
            value = CalculateValue(value);
            if (CanUpdateTarget(targetProperty, value))
            {
                var ars = NotificationArgs.CreateFromSource(targetProperty, value);
                UpdateTarget(targetObject, targetProperty, value);
            }
        }

        // While Initialize runs, and for the value it hands to XAML, a change of the target is not written to the source: a
        // two-way binding wrote the target's default (or the value the view-model had just given it) back into the view-model.
        private bool _initializing;
        private object? _lastTargetValue = DependencyProperty.UnsetValue;
        private TargetWatcher? _watcher;

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public object? Initialize(DependencyObject targetObject, DependencyProperty targetProperty, CacheStrategy cacheStrategy)
        {
            _initializing = true;
            using var scope = BindingLog.Enter(Description, targetObject);
            try
            {
                var value = InitializeCore(targetObject, targetProperty, cacheStrategy);
                _lastTargetValue = value;
                return value;
            }
            finally
            {
                _initializing = false;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private object? InitializeCore(DependencyObject targetObject, DependencyProperty targetProperty, CacheStrategy cacheStrategy)
        {
            FastBindingsDiagnostics.Count(ref FastBindingsDiagnostics._started);
            _sourceStateManagers = StateManagerFactory.Build(Sources, targetObject, _dataContextParams, cacheStrategy, _treeHelper, Description);
            if (!_sourceStateManagers.Any())
            {
                if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.SourcesInvalid, detail: "no source in '" + Sources + "'", target: targetObject, binding: Description);
                return DependencyProperty.UnsetValue;
            }
            _targetObjectRef.Target = targetObject;
            _targetPropertyRef.Target = targetProperty;
            var initialTarget = targetObject;
            // A plain one-source binding of a CommonBinding pushes its value changes itself (DirectPush): nothing else to apply to
            // the value, so no lookups by name, no publisher and no checks per change.
            if (_sourceStateManagers.Length >= 1 && _sourceStateManagers[0] is SourceViewModelStateManager<T> first
                && _treeHelper is LightViewModelTreeHelper && cacheStrategy == CacheStrategy.None && _dataContextParams.AnchorObject == null
                && !HasConverter && !HasNotification && TargetNullValue == null && !_arg.MapsValues && CanTrackViewModelChanges)
            {
                first.DirectPush = PushDirect;
                _direct = first;
            }

            if (CanTrackTargetChanges && ReflectionUtility.BildPropertyInfo(targetObject, targetProperty.Name).HasGetter)
            {
                _watcher?.Stop();
                _watcher = TargetWatcher.Watch(initialTarget, targetProperty, OnDependencyPropertyChanged);
            }

            var targetContextObject = _dataContextParams.GetDataContextTarget(targetObject);
            var dataContext = _dataContextParams.GetDataContext(targetContextObject);
            var applyOnTimeMode = false;
            var isOneTimeOnly = Mode == BindingMode.OneTime;
            var applyValue = true;
            if (targetContextObject != null)
            {
                if (isOneTimeOnly && dataContext != null)
                {
                    applyValue = false;
                    applyOnTimeMode = true;
                }
                else
                {
                    applyValue = !VisualTreeHelperEx.SubscribeOnDataContext(targetContextObject,
                    OnDataContextChanged);
                }
            }

            if (applyValue)
            {
                return TargetNullValue ?? targetProperty.DefaultMetadata.DefaultValue;
            }

            if (!applyOnTimeMode && !CanTrackOnlyTargetChanges)
            {
                foreach (var stateManager in _sourceStateManagers)
                {
                    stateManager.ListenTo(this, Updated, OnViewModelValueUpdated);
                    stateManager.Subscribe(dataContext);
                }
            }
            if (dataContext == null)
            {
                return  TargetNullValue ?? targetProperty.DefaultMetadata.DefaultValue;
            }

            var converterFunc = _convertersProxy.FindForwardConverter(dataContext);
            object? value;
            if (converterFunc == null)
            {
                value = _sourceStateManagers.First().GetSourceProperty(dataContext, true);
            }
            else
            {
                try
                {
                    var values = _sourceStateManagers.Select(manager => manager.GetSourceProperty(dataContext, true)).ToArray();
                    var args = new ConverterArgs(values, targetProperty.PropertyType);
                    value = converterFunc(args);
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.ForwardConverterThrew, ex, ConverterDetail(), initialTarget, dataContextType: dataContext.GetType(), binding: Description);
                    value = new ExceptionHolder(ex);
                }
            }
            value = CalculateValue(value);
            return CanUpdateTarget(targetProperty, value) ? value : (targetProperty.DefaultMetadata.DefaultValue ?? DependencyProperty.UnsetValue);
        }

        // A value is shown as it is (or TargetNullValue for null); only a failure shows FallBackValue. The test was inverted: every
        // good value was replaced by FallBackValue when one was set, and a failure was handed on as the exception's holder.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private object? CalculateValue(object? val) => _arg.CalculateValue(val);

        // The pusher for the last source type seen: a binding's source is nearly always one type, so no lookup per change.
        private Type? _pushType;
        private string? _pushName;
        private Action<DependencyObject, object>? _pusher;
        private SourceViewModelStateManager<T>? _direct;
        private int _refreshQueued;

        /// <summary>
        /// A value change on the direct path: the target written straight from the source object through one delegate. Returns
        /// false — the general path takes the change — where no delegate fits the types, or if reading or writing threw (that path
        /// turns it into the fallback value). Off the target's dispatcher it only asks that thread to read the path's end again.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private bool PushDirect(object source, string name)
        {
            if (_updatingSource)
                return true;
            if (!(_targetObjectRef.Target is DependencyObject target) || !(_targetPropertyRef.Target is DependencyProperty property))
                return true;
            var dispatcher = target.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                // A change on another thread: what it read may be overtaken before the UI thread applies it (another worker, a
                // DataContext swap), so it only asks the UI thread to read the path's end again — the last read applied is the
                // latest — and never waits for it (Invoke blocked the worker, and deadlocked a UI thread waiting for that worker).
                if (Interlocked.Exchange(ref _refreshQueued, 1) == 0)
                    dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(RefreshDirect));
                return true;
            }
            var type = source.GetType();
            if (!ReferenceEquals(type, _pushType) || !ReferenceEquals(name, _pushName))
            {
                _pusher = DirectPushers.For(type, name, property);
                _pushType = type;
                _pushName = name;
            }
            var pusher = _pusher;
            if (pusher == null)
                return false;
            _updatingTarget = true;
            try
            {
                FastBindingsDiagnostics.Count(ref FastBindingsDiagnostics._directPushes);
                _lastTargetValue = DependencyProperty.UnsetValue;
                pusher(target, source);
                return true;
            }
            catch (Exception ex)
            {
                // the general path takes this change, and reports what it meets there
                if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.FastPathUnavailable, ex, $"the direct push of {name} threw", target, binding: Description);
                return false;
            }
            finally
            {
                _updatingTarget = false;
            }
        }

        private string ConverterDetail() => $"converter {(_convertersProxy.Converter?.GetType().Name ?? _convertersProxy.ConverterPath ?? "")}{(_convertersProxy.ConverterName != null ? " '" + _convertersProxy.ConverterName + "'" : "")}";

        private void RefreshDirect()
        {
            var timing = FastBindingsDiagnostics.Begin();
            try
            {
                RefreshDirectUntimed();
            }
            finally
            {
                FastBindingsDiagnostics.End(ref FastBindingsDiagnostics._refreshTicks, timing);
            }
        }

        private void RefreshDirectUntimed()
        {
            Volatile.Write(ref _refreshQueued, 0);   // before reading: a change from now on asks again
            _direct?.RefreshFromCurrent();
        }

        // the listener for the source state managers, made once for every binding (see WeakEventPublisher.Listen)
        private static readonly Action<object, object, object?> Updated = (manager, sender, value) => ((BindingUpdateManager<T>)manager).OnViewModelValueUpdated(sender, value!);

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void OnViewModelValueUpdated(object? sender, object value)
        {
            FastBindingsDiagnostics.Count(ref FastBindingsDiagnostics._generalPushes);
            if (_updatingSource)
            {
                return;
            }
            var target = _targetObjectRef.Target as DependencyObject;
            var property = _targetPropertyRef.Target as DependencyProperty;
            if (target == null || property == null)
            {
                return;
            }
            var dispatcher = target.Dispatcher;
            if (dispatcher.CheckAccess())
            {
                OnViewModelValueUpdated(target, property, sender, value);
            }
            else
            {
                // queued, never waited for: Invoke blocked the worker, and deadlocked a UI thread that waited for that worker
                Action action = () => OnViewModelValueUpdated(target, property, sender, value);
                dispatcher.BeginInvoke(DispatcherPriority.Render, action);
            }
        }

        private void OnViewModelValueUpdated(DependencyObject target, DependencyProperty property, object? sender, object? value)
        {
            using var scope = BindingLog.Enter(Description, target);
            var hasConverter = HasConverter;
            var hasNotification = HasNotification;
            object? dataContext = null;
            if (hasConverter || hasNotification)
            {
                var dataContextTarget = _dataContextParams.GetDataContextTarget(target);
                dataContext = _dataContextParams.GetDataContext(dataContextTarget);
            }
            var converterFunc = hasConverter ? _convertersProxy.FindForwardConverter(dataContext) : null;
            if (converterFunc == null)
            {
                if (_sourceStateManagers.Length == 0 || !ReferenceEquals(sender, _sourceStateManagers[0]))
                    return;
            }
            else
            {
                if (value is ExceptionHolder)
                    value = (value as ExceptionHolder)?.Exception;

                var values = _sourceStateManagers.Select(man => ReferenceEquals(sender, man) ?
                value : man.GetSourceProperty(dataContext, false)).ToArray();
                var args = new ConverterArgs(values, property.PropertyType);
                try
                {
                    value = converterFunc(args) ?? TargetNullValue;
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.ForwardConverterThrew, ex, ConverterDetail(), target, value, dataContext?.GetType(), Description);
                    value = new ExceptionHolder(ex);
                }
            }

            value = CalculateValue(value);
            if (CanUpdateTarget(property, value))
            {
                try
                {
                    if (!hasNotification || NeedNotify(dataContext, NotificationArgs.CreateFromSource(sender, value)))
                        UpdateTarget(target, property, value);
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.NotificationFilterThrew, ex, "notification " + (_notificationProxy.NotificationName ?? ""), target, value, dataContext?.GetType(), Description);
                }
            }
        }


        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            var timing = FastBindingsDiagnostics.Begin();
            try
            {
                OnDataContextChangedUntimed(sender, e);
            }
            finally
            {
                FastBindingsDiagnostics.End(ref FastBindingsDiagnostics._dataContextTicks, timing);
            }
        }

        private void OnDataContextChangedUntimed(object sender, DependencyPropertyChangedEventArgs e)
        {
            FastBindingsDiagnostics.Count(ref FastBindingsDiagnostics._dataContextChanges);
            var target = _targetObjectRef.Target as DependencyObject;
            var property = _targetPropertyRef.Target as DependencyProperty;
            if (target == null || property == null)
            {
                return;
            }
            using var scope = BindingLog.Enter(Description, target);

            var dataContextTarget = _dataContextParams.GetDataContextTarget(target);
            foreach (var manager in _sourceStateManagers)
            {
                manager.Unsubscribe();
            }
            if (!ReferenceEquals(sender, dataContextTarget) || Mode == BindingMode.OneTime)
            {
                VisualTreeHelperEx.UnSubscribeOnDataContext(sender as DependencyObject, OnDataContextChanged);
                if (!ReferenceEquals(sender, dataContextTarget))
                    return;
            }

            var converterFunc = _convertersProxy.FindForwardConverter(e.NewValue);
            ConverterArgs args = new ConverterArgs(new object[_sourceStateManagers.Length], property.PropertyType);
            var hasConverter = converterFunc != null;
            var canTrack = CanTrackViewModelChanges;
            if (e.NewValue != null)
            {
                for (int index = 0; index < _sourceStateManagers.Length; index++)
                {
                    var manager = _sourceStateManagers[index];
                    if (canTrack)
                    {
                        manager.Subscribe(e.NewValue);
                    }
                    if (hasConverter)
                    {
                        args.Values[index] = manager.GetSourceProperty(e.NewValue, false);
                    }
                    else if (index == 0)
                        args.Values[index] = manager.GetSourceProperty(e.NewValue, true);
                }
            }
            object? value;
            if (converterFunc == null)
            {
                value = args.Values.FirstOrDefault();
            }
            else
            {
                try
                {
                    value = converterFunc(args);
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.ForwardConverterThrew, ex, ConverterDetail(), target, dataContextType: e.NewValue?.GetType(), binding: Description);
                    value = new ExceptionHolder(ex);
                }
            }
            value = CalculateValue(value);
            if (CanUpdateTarget(property, value))
            {
                var ars = NotificationArgs.CreateFromTarget(sender, value);
                try
                {
                    if (NeedNotify(e.NewValue, ars))
                        UpdateTarget(target, property, value);
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.NotificationFilterThrew, ex, "notification " + (_notificationProxy.NotificationName ?? ""), target, value, e.NewValue?.GetType(), Description);
                }
            }
        }

        // Whether a converter or a notification filter is configured at all: when neither is, a value change needs neither the
        // DataContext nor a lookup nor NotificationArgs.
        private bool HasConverter => _convertersProxy.Converter != null || !string.IsNullOrEmpty(_convertersProxy.ConverterName);
        private bool HasNotification => _notificationProxy.Notification != null || !string.IsNullOrEmpty(_notificationProxy.NotificationName);

        private bool CanTrackViewModelChanges =>
            Mode == BindingMode.Default || Mode == BindingMode.OneWay
            || Mode == BindingMode.TwoWay;

        private bool CanTrackTargetChanges =>
            CanTrackOnlyTargetChanges || Mode == BindingMode.TwoWay;

        private bool CanTrackOnlyTargetChanges =>
            Mode == BindingMode.OneWayToSource;

        private static bool CanUpdateTarget(object? value)
           => !(value is ExceptionHolder);

        // The value type that last passed the type check for this binding's property: the same type passes again without
        // GetType().IsAssignableFrom on every change.
        private Type? _validValueType;

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private bool CanUpdateTarget(DependencyProperty property, object? value)
        {
            if (!CanUpdateTarget(value))
                return false;
            if (value != null && ReferenceEquals(value.GetType(), _validValueType))
                return true;
            if (!ReflectionUtility.IsValidType(value, property.PropertyType))
            {
                if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.ValueNotAssignable, detail: $"{property.Name} is {property.PropertyType.Name}, the value is {value?.GetType().Name}",
                    target: _targetObjectRef.Target, value: value, binding: Description);
                return false;
            }
            _validValueType = value?.GetType();
            return true;
        }

        private void UpdateTarget(DependencyObject target, DependencyProperty property, object? value)
        {
            _updatingTarget = true;
            try
            {
                FastBindingsDiagnostics.Count(ref FastBindingsDiagnostics._targetWrites);
                _lastTargetValue = DependencyProperty.UnsetValue;
                target.SetValue(property, value);
            }
            catch (Exception ex)
            {
                // a value the property's validation refuses, or a target owned by another thread
                if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.TargetRefusedValue, ex, $"setting {target.GetType().Name}.{property.Name}", target, value, binding: Description);
            }
            finally
            {
                _updatingTarget = false;
            }
        }

        private void OnDependencyPropertyChanged(object? newValue)
        {
            var timing = FastBindingsDiagnostics.Begin();
            try
            {
                OnDependencyPropertyChangedUntimed(newValue);
            }
            finally
            {
                FastBindingsDiagnostics.End(ref FastBindingsDiagnostics._sourceWriteTicks, timing);
            }
        }

        private void OnDependencyPropertyChangedUntimed(object? newValue)
        {
            if (_updatingTarget || _initializing)
                return;
            // the value Initialize handed to XAML, assigned now: it came from the view-model
            var handed = _lastTargetValue;
            _lastTargetValue = DependencyProperty.UnsetValue;
            if (!ReferenceEquals(handed, DependencyProperty.UnsetValue) && Equals(handed, newValue))
                return;

            var target = _targetObjectRef.Target as DependencyObject;
            var property = _targetPropertyRef.Target as DependencyProperty;
            if (target == null || property == null)
            {
                return;
            }
            using var scope = BindingLog.Enter(Description, target);
            var dataContext = _dataContextParams.GetDataContext(_dataContextParams.GetDataContextTarget(target));
            var targetValue = target.GetValue(property);
            var val = targetValue;
            var backConverterFunc = _convertersProxy.FindBackConverter(dataContext);
            if (backConverterFunc != null)
            {
                try
                {
                    val = backConverterFunc(new ConverterBackArgs() { Value = targetValue });
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.BackConverterThrew, ex, ConverterDetail(), target, targetValue, dataContext?.GetType(), Description);
                    return;
                }
            }
            bool notify;
            try
            {
                notify = NeedNotify(dataContext, NotificationArgs.CreateFromTarget(target, val));
            }
            catch (Exception ex)
            {
                if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.NotificationFilterThrew, ex, "notification " + (_notificationProxy.NotificationName ?? ""), target, val, dataContext?.GetType(), Description);
                return;
            }
            if (notify)
            {
                FastBindingsDiagnostics.ObserveSourceWrite(target, property.Name, val);
                UpdateSource(val);
            }
        }

        private bool NeedNotify(object? dataContext, NotificationArgs args)
        {
            args.Name = _notificationProxy.NotificationName;   // the filter is told which notification it is, as on Avalonia
            _notificationProxy.FindNotification(dataContext)?.Notify(args);
            return !args.Handled;
        }

        private void UpdateSource(params object?[] values)
        {
            FastBindingsDiagnostics.Count(ref FastBindingsDiagnostics._sourceWrites);
            // set while the source is written: its PropertyChanged must not come back into the target (it was never set)
            _updatingSource = true;
            for (int index = 0; index < _sourceStateManagers.Length; index++)
            {
                var manager = _sourceStateManagers[index];
                try
                {
                    manager.SetSourceProperty(_arg.CalculateBackValue(values.ElementAtOrDefault(index)));
                }
                catch (Exception ex)
                {
                    if (BindingLog.IsOn) BindingLog.Report(BindingIssueKind.SetterThrew, ex, "writing back to the source", _targetObjectRef.Target, values.ElementAtOrDefault(index), binding: Description);
                }
                finally
                {
                    _updatingSource = false;
                }
            }
        }
    }
}
