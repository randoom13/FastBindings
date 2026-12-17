using System.Collections.ObjectModel;
using System.ComponentModel;

namespace FastBindings
{
    public abstract class BaseOneWayBinding
    {
        internal abstract void Initialize(BindableObject view);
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
    }

    public class OneWayBindingCollection : ObservableCollection<BaseOneWayBinding>
    {
        // Custom behavior can be added here if needed
    }

    public static class AttachedOneWayBindings
    {
        public static readonly BindableProperty CollectionsProperty =
            BindableProperty.CreateAttached(
                "Collections",
                typeof(OneWayBindingCollection),
                typeof(AttachedOneWayBindings),
                default(OneWayBindingCollection),
                propertyChanged: OnCollectionsChanged);

        public static OneWayBindingCollection GetCollections(BindableObject element)
        {
            return (OneWayBindingCollection)element.GetValue(CollectionsProperty);
        }

        public static void SetCollections(BindableObject element, OneWayBindingCollection value)
        {
            element.SetValue(CollectionsProperty, value);
            InitializeBindings(element, value);
        }
        private static void OnCollectionsChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (oldValue is OneWayBindingCollection oldCollection)
            {
                // Optionally handle cleanup of old bindings here
            }

            if (newValue is OneWayBindingCollection newCollection)
            {
                InitializeBindings(bindable, newCollection);
            }
        }


        private static void InitializeBindings(BindableObject bindable, OneWayBindingCollection bindings)
        {
            if (bindings != null)
            {
                foreach (var binding in bindings)
                {
                    binding.Initialize(bindable);
                }
            }
        }
    }
}