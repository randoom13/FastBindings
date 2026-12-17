using System.Collections.ObjectModel;
using System.Windows.Controls;
using FastBindings.Tests.Views;
using Xunit;

namespace FastBindings.Tests
{
    /// <summary>
    /// Every feature of the bindings in one view: those of 1.1.3 (so a change does not break them) and Values, BackValues,
    /// TargetNullValue and FallbackValue (new since). The same tests run for MAUI and WPF.
    /// </summary>
    public class FeatureTests
    {
        private static (Shown<Features> Ui, FeatureVm Vm) Show()
        {
            var vm = new FeatureVm();
            return (Ui.Show(new Features(), vm), vm);
        }

        private static string? Text(Shown<Features> ui, string name) => ui.Find<TextBlock>(name).Text;

        [WpfFact]
        public void Several_sources_go_through_one_converter()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("on+b", Text(ui, "Joined"));
            vm.B = "c";
            Ui.Settle();
            Assert.Equal("on+c", Text(ui, "Joined"));
        }

        [WpfFact]
        public void A_converter_from_the_resources_converts()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("> on", Text(ui, "Prefixed"));
            vm.A = "off";
            Ui.Settle();
            Assert.Equal("> off", Text(ui, "Prefixed"));
        }

        [WpfFact]
        public void OneTime_reads_the_value_once()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("on", Text(ui, "Once"));
            vm.A = "off";
            Ui.Settle();
            Assert.Equal("on", Text(ui, "Once"));
        }

        [WpfFact]
        public void OneWayToSource_writes_only_to_the_view_model()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            var box = ui.Find<TextBox>("ToSource");
            // as in 1.1.3, the box starts with the view-model's value (Avalonia's own binding leaves it empty); later
            // changes of the view-model do not reach it
            Assert.Equal("from the view-model", box.Text);
            vm.Typed = "changed in the view-model";
            vm.Raise(nameof(vm.Typed));
            Ui.Settle();
            Assert.Equal("from the view-model", box.Text);
            box.Text = "typed";
            Ui.Settle();
            Assert.Equal("typed", vm.Typed);
        }

        [WpfFact]
        public void A_notification_filter_holds_back_an_update()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            vm.Blocked = true;
            vm.A = "held";
            Ui.Settle();
            Assert.Equal("on", Text(ui, "Gated"));
            vm.Blocked = false;
            vm.A = "let through";
            Ui.Settle();
            Assert.Equal("let through", Text(ui, "Gated"));
        }

        [WpfFact]
        public void A_property_of_another_control_is_a_source()
        {
            var (ui, _) = Show();
            using var __ = ui;
            Assert.Equal("from the box", Text(ui, "Mirror"));
            ui.Find<TextBox>("Source").Text = "changed";
            Ui.Settle();
            Assert.Equal("changed", Text(ui, "Mirror"));
        }

        [WpfFact]
        public void A_control_that_declares_its_property_again_is_a_source()
        {
            var (ui, _) = Show();
            using var __ = ui;
            Assert.Equal("hidden", Text(ui, "MirrorHidden"));
        }

        [WpfFact]
        public void An_async_binding_shows_what_a_task_gives()
        {
            var (ui, _) = Show();
            using var __ = ui;
            Assert.Equal("later", Text(ui, "Later"));
        }

        [WpfFact]
        public void A_one_way_binding_calls_a_method_with_each_value()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            vm.A = "second";
            Ui.Settle();
            Assert.Equal(new object?[] { "on", "second" }, vm.Notes);
        }

        [WpfFact]
        public void Values_map_what_the_converter_returned()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("loud", Text(ui, "AfterConverter"));   // "on" -> Upper -> "ON" -> the table
            vm.A = "quiet";
            Ui.Settle();
            Assert.Equal("QUIET", Text(ui, "AfterConverter"));
        }

        [WpfFact]
        public void TargetNullValue_shows_for_null_when_the_table_has_no_null_row()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("ON", Text(ui, "NullRowMissing"));
            vm.Maybe = null;
            Ui.Settle();
            Assert.Equal("none", Text(ui, "NullRowMissing"));
        }

        [WpfFact]
        public void A_key_written_as_text_matches_a_bool()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("yes", Text(ui, "BoolKeys"));
            vm.V = false;
            Ui.Settle();
            Assert.Equal("no", Text(ui, "BoolKeys"));
        }

        [WpfFact]
        public void A_row_added_to_the_table_maps_the_next_value()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("first", Text(ui, "LiveTable"));
            var resource = ui.View.Resources["Live"];
            var rows = (resource as ValueItemArrayExtension)?.Items ?? (ObservableCollection<ValueItem>)resource!;
            rows.Add(new ValueItem("off", "second"));
            vm.A = "off";
            Ui.Settle();
            Assert.Equal("second", Text(ui, "LiveTable"));
        }

        [WpfFact]
        public void An_async_binding_maps_values()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("switched on", Text(ui, "AsyncMapped"));
            vm.A = null;
            Ui.Settle();
            Assert.Equal("nothing", Text(ui, "AsyncMapped"));
        }

        [WpfFact]
        public void BackValues_map_what_OneWayToSource_writes()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            ui.Find<TextBox>("BackToSource").Text = "ON";
            Ui.Settle();
            Assert.Equal("on", vm.Typed2);
            ui.Find<TextBox>("BackToSource").Text = "other";
            Ui.Settle();
            Assert.Equal("other", vm.Typed2);
        }

        [WpfFact]
        public void A_one_way_binding_maps_values()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("switched on", Text(ui, "OneWayMapped"));
            vm.A = "plain";
            Ui.Settle();
            Assert.Equal("plain", Text(ui, "OneWayMapped"));
        }

        [WpfFact]
        public void A_failure_shows_the_fallback_not_a_row_of_the_table()
        {
            var (ui, vm) = Show();
            using var _ = ui;
            Assert.Equal("switched on", Text(ui, "Falls"));
            vm.ThrowOnRead = true;
            Ui.Settle();
            Assert.Equal("fell", Text(ui, "Falls"));
        }
    }
}
