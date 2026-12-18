using UnityEngine.UIElements;

namespace Facet
{
    public static partial class Controls
    {
        /// A percentage editor backed by a multiplier. Reset goes through the same undo path as typing.
        public static Control<float> ScaleSlider(VisualElement parent, string label, Bind<float> multiplier,
            float min = OverlayScale.Min, float max = OverlayScale.Max, float step = 0.05f, string reset = "Reset")
        {
            var percent = Bind.To(() => multiplier.Get() * 100f, value => multiplier.Set(value / 100f));
            var row = Slider(parent, label, percent, o =>
            {
                o.Min = min * 100f;
                o.Max = max * 100f;
                o.Step = step * 100f;
                o.Format = "0.##";
                o.Default = 100f;
            });
            Ui.Muted(row.Root, "%").style.flexShrink = 0;
            var button = Ui.Btn(row.Root, reset, () => row.Set(100f));
            button.style.flexShrink = 0;
            button.style.marginRight = 0;
            return row;
        }

        public static VisualElement LeadingToggleGroup(VisualElement parent, string label, Bind<bool> value)
        {
            var body = ToggleGroup(parent, label, value, out var toggle);
            var input = toggle.Root.Q("control") ?? toggle.Input;
            toggle.Root.Insert(0, input);
            input.style.marginLeft = 0;
            input.style.marginRight = Theme.For(parent).Sizes.Gap;
            return body;
        }
    }
}
