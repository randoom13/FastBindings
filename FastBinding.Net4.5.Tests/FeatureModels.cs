using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FastBindings.Interfaces;

namespace FastBindings.Tests
{
    /// <summary>The view-model of <see cref="Views.Features"/>: one property or method per feature it shows.</summary>
    public sealed class FeatureVm : Observable, IForwardValueConverter, INotificationFilter
    {
        private string? _a = "on";
        private string _b = "b";
        private string? _maybe = "on";
        private bool _v = true;
        private bool _throw;

        public string? A { get => _a; set => Set(ref _a, value); }
        public string B { get => _b; set => Set(ref _b, value); }
        public string? Maybe { get => _maybe; set => Set(ref _maybe, value); }
        public bool V { get => _v; set => Set(ref _v, value); }
        public string? Typed { get; set; } = "from the view-model";
        public string? Typed2 { get; set; }
        public Task<string> Later { get; } = Task.FromResult("later");

        /// <summary>While set, the notification filter named Gate stops updates.</summary>
        public bool Blocked { get; set; }

        /// <summary>What the one-way binding with the method target was given, in order.</summary>
        public List<object?> Notes { get; } = new List<object?>();
        public void Note(object? value) => Notes.Add(value);

        public string Throwing => _throw ? throw new InvalidOperationException("no value") : "on";
        public bool ThrowOnRead { get => _throw; set { _throw = value; Raise(nameof(Throwing)); } }

        public object Convert(string? converterName, ConverterArgs args) => converterName switch
        {
            "Join" => string.Join("+", args.Values),
            "Upper" => (args.Values[0] as string)?.ToUpperInvariant() ?? "",
            _ => args.Values[0] ?? "",
        };

        public void Notify(NotificationArgs args)
        {
            if (args.Name == "Gate" && Blocked)
                args.Handled = true;
        }
    }

    /// <summary>A text box that declares TextProperty again, as a control may hide its base type's field.</summary>
    public sealed class Hider : System.Windows.Controls.TextBox
    {
        public static new readonly System.Windows.DependencyProperty TextProperty = System.Windows.Controls.TextBox.TextProperty;
    }

    /// <summary>A converter given as a resource: Converter={StaticResource Prefix}.</summary>
    public sealed class PrefixConverter : IForwardValueConverter
    {
        public object Convert(string? converterName, ConverterArgs args) => "> " + args.Values[0];
    }
}
