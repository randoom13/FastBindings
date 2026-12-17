using Avalonia;
using System;
using System.Collections.ObjectModel;

namespace FastBindings
{
    public class ValueItem
    { 
        public object? Keys { get; set; }
        public object? Value { get; set; }

        public ValueItem() { }
        public ValueItem(object? key, object? value)
        {
            Keys = key;
            Value = value;
        }
    }

    public class ValueItemArrayExtension : AvaloniaObject
    {
        public ValueItemArrayExtension()
        {
        }

        public ValueItemArrayExtension(ObservableCollection<ValueItem> items)
        {
            Items = items;
        }

        public ObservableCollection<ValueItem> Items { get; set; } = new ObservableCollection<ValueItem>();

        public object? ProvideValue(IServiceProvider serviceProvider)
        {
            return Items;
        }
    }
}
