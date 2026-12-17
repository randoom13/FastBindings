using System;
using System.Collections.ObjectModel;
using System.Windows.Markup;

namespace FastBindings
{
    // Define a simple class to hold key-value pairs.
    public class ValueItem
    {
        public object? Keys { get; set; }
        public object? Value { get; set; }

        public ValueItem() { }

        public ValueItem(string? key, string? value)
        {
            Keys = key;
            Value = value;
        }
    }

    public class ValueItemArrayExtension : MarkupExtension
    {
        public ValueItemArrayExtension() 
        {
        }

        public ValueItemArrayExtension(ObservableCollection<ValueItem> items)
        {
            Items = items;
        }
        // ObservableCollection to hold the ValueItems.
        public ObservableCollection<ValueItem> Items { get; set; } = new ObservableCollection<ValueItem>();

        // This method is called by WPF XAML engine to resolve and return the collection.
        public override object? ProvideValue(IServiceProvider serviceProvider)
        {
            return Items;
        }
    }
}