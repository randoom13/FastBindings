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
}
