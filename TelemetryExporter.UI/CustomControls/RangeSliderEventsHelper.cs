namespace TelemetryExporter.UI.CustomControls
{
    public static class RangeSliderEventsHelper
    {
        public static void SubscribeEvents(RangeSlider slider)
        {
            slider.Loaded += slider.OnContentLoaded;
            // The control can resize before its content has the new width.
            slider.Content.SizeChanged += slider.OnContentSizeChanged;
        }

        public static void UnsubscribeEvents(RangeSlider slider)
        {
            slider.Loaded -= slider.OnContentLoaded;
            slider.Content.SizeChanged -= slider.OnContentSizeChanged;
        }
    }
}
