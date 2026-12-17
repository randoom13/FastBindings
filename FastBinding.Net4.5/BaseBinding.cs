using FastBindings.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;

namespace FastBindings
{
    public class BindingValueArg
    {
        public object? CalculateValue(object? val)
        {
            if (val is ExceptionHolder)
            {
                return FallBackValue ?? val;
            }
            if (_forwardHolder.Has)
            {
                // a value the table leaves null (null with no {x:Null} row) still takes TargetNullValue
                return _forwardHolder.CalculateValue(val) ?? TargetNullValue;
            }

            return val ?? TargetNullValue;
        }

        // whether either table maps anything: a binding that maps no value may skip this step (the direct push)
        internal bool MapsValues => _forwardHolder.Has || _backHolder.Has;

        public object? TargetNullValue { get; set; }
        public object? FallBackValue { get; set; }


        private ValuesHolder _forwardHolder = new ValuesHolder();
        private ValuesHolder _backHolder = new ValuesHolder();

        public IEnumerable<ValueItem>? Values
        {
            get => _forwardHolder.Values;
            set
            {
                _forwardHolder.Values = value;
            }
        }

        public IEnumerable<ValueItem>? BackValues
        {
            get => _backHolder.Values;
            set
            {
                _backHolder.Values = value;
            }
        }

        public object? CalculateBackValue(object? val)
        {
            // the target's value mapped back through BackValues (upstream mapped it through Values, the forward table)
            return _backHolder.Has ? _backHolder.CalculateValue(val) : val;
        }
    }

    public abstract class BaseBinding : MarkupExtension
    {
        [DefaultValue(null)]
        public object? TargetNullValue
        {
            get => _arg.TargetNullValue;
            set => _arg.TargetNullValue = value;
        }

        [DefaultValue(null)]
        public object? FallbackValue
        {
            get => _arg.FallBackValue;
            set => _arg.FallBackValue = value;
        }

        /// <summary>The name this property had before <see cref="FallbackValue"/>; XAML written with it keeps working.</summary>
        [DefaultValue(null)]
        public object? FallBackValue
        {
            get => _arg.FallBackValue;
            set => _arg.FallBackValue = value;
        }

        protected readonly BindingValueArg _arg = new BindingValueArg();

        [DefaultValue(CacheStrategy.None)]
        public CacheStrategy CacheStrategy { get; set; }


        [DefaultValue(null)]
        public IEnumerable<ValueItem>? Values
        {
            get => _arg.Values;
            set
            {
                _arg.Values = value;
            }
        }

        [DefaultValue(null)]
        public IEnumerable<ValueItem>? BackValues
        {
            get => _arg.BackValues;
            set
            {
                _arg.BackValues = value;
            }
        }


        /* track binding likes
         <TextBox>
        <TextBox.Foreground>
            <SolidColorBrush Color = "{custom:CommonBinding Color}" />
        </TextBox.Foreground >
        </TextBox >*/
        protected void PrepareInitialization(DependencyObject targetObject, DependencyProperty targetProperty)
        {
            var topParent = targetObject;
            RoutedEventHandler? handler = null;
            handler = (sender, _) =>
            {
                if (handler == null)
                    return;

                VisualTreeHelperEx.UnSubscribeOnLoaded(topParent, handler);
                handler = null;
                LazyInitialization(targetObject, targetProperty, null);
            };
            if (!VisualTreeHelperEx.SubscribeOnLoaded(topParent, handler))
                handler = null;
        }

        protected void PrepareInitialization(IServiceProvider serviceProvider, DependencyObject targetObject,
            DependencyProperty targetProperty)
        {
            var objectProvider = serviceProvider.GetService(typeof(IRootObjectProvider)) as IRootObjectProvider;
            var topParent = objectProvider?.RootObject as DependencyObject;
            RoutedEventHandler? handler = null;
            handler = (sender, _) =>
            {
                if (handler == null)
                    return;

                VisualTreeHelperEx.UnSubscribeOnLoaded(topParent, handler);
                handler = null;
                var dataContextParent = VisualTreeHelperEx.FindParentByValue(topParent, targetObject);
                LazyInitialization(targetObject, targetProperty, dataContextParent);
            };
            if (!VisualTreeHelperEx.SubscribeOnLoaded(topParent, handler))
                handler = null;
        }

        internal abstract void LazyInitialization(DependencyObject targetObject, DependencyProperty targetProperty,
            DependencyObject? dataContextObj);

    }

}
