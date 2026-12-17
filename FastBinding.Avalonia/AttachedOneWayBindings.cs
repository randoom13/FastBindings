using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FastBindings
{
    public abstract class BaseOneWayBinding : AvaloniaObject
    {
        internal abstract void Initialize(Control control);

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

        [DefaultValue(null)]
        public IEnumerable<ValueItem>? Values
        {
            get => _arg.Values;
            set
            {
                _arg.Values = value;
            }
        }

        protected readonly BindingValueArg _arg = new BindingValueArg();

        [DefaultValue(CacheStrategy.None)]
        public CacheStrategy CacheStrategy { get; set; }
    }

    public class OneWayBindingCollection : AvaloniaList<BaseOneWayBinding>
    {
        // Custom behavior can be added here if needed
    }

    public class AttachedOneWayBindings
    {
        public static readonly AttachedProperty<OneWayBindingCollection> CollectionsProperty =
        AvaloniaProperty.RegisterAttached<AttachedOneWayBindings, Control, OneWayBindingCollection>("Collections");

        public static OneWayBindingCollection GetCollections(Control element)
        {
            return element.GetValue(CollectionsProperty);
        }

        public static void SetCollections(Control element, OneWayBindingCollection value)
        {
            element.SetValue(CollectionsProperty, value);
            foreach (var binding in value.OfType<BaseOneWayBinding>()) 
            {
                binding.Initialize(element);
            }
        }
    }
}
