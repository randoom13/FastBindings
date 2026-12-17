using FastBindings.Helpers;
using System.Collections.Generic;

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
                return _forwardHolder.CalculateValue(val);
            }

            return val ?? TargetNullValue;
        }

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
            return _forwardHolder.Has ? _forwardHolder.CalculateValue(val) : val;
        }
    }
}
