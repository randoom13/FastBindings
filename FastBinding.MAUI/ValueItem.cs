using System.Collections.ObjectModel;

namespace FastBindings
{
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

    [ContentProperty(nameof(Items))]
    public class ValueItemArrayExtension : IMarkupExtension<IEnumerable<ValueItem>>
     {
         public ObservableCollection<ValueItem> Items { get; set; } = new ObservableCollection<ValueItem>();

         // This method is called to provide the value for the markup extension.
         public IEnumerable<ValueItem> ProvideValue(IServiceProvider serviceProvider)
         {
             return Items;
         }

         object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider)
         {
             return Items;
         }
     }
}
