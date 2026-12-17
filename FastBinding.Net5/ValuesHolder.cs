using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace FastBindings
{
    internal class ValuesHolder
    {
        public object? CalculateValue(object? val)
        {
            if (!Has || val == null)
                return _nullValues;
            
            var result = _vals!.TryGetValue(val, out object? obj) ? obj : val;
            return result;
        }

        // read for every value, so kept rather than asked of the collection each time
        public bool Has { get; private set; }
        private IEnumerable<ValueItem>? _values;
        private object? _nullValues;

        public IEnumerable<ValueItem>? Values
        {
            get => _values;
            set
            {
                var collection = _values as INotifyCollectionChanged;
                if (collection != null)
                {
                    collection.CollectionChanged -= OnNotifyCollectionChanged;
                }
                _values = value;
                collection = Values as INotifyCollectionChanged;
                if (collection != null)
                {
                    collection.CollectionChanged += OnNotifyCollectionChanged;
                }
                CalculateVals();
            }
        }

        private void CalculateVals()
        {
            _vals = null;
            Has = Values?.Any() == true;
            if (Has)
            {
                _vals = new Dictionary<object, object>();
                _nullValues = null;
                foreach (var item in Values!.Where(it => it.Value != null))
                {
                    var key = item.Keys;
                    if (key == null)
                    {
                        _nullValues = item.Value;
                    }
                    else
                        _vals[key] = item.Value!;
                }
            }
        }

        private Dictionary<object, object>? _vals;

        private void OnNotifyCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            CalculateVals();
        }
    }
}
