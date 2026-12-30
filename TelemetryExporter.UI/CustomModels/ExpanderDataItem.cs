namespace TelemetryExporter.UI.CustomModels
{
    public class ExpanderDataItem
    {
        public string? Category { get; set; }

        public List<WidgetData> Widgets { get; set; } = [];
    }
}
