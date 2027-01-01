using System.ComponentModel;

using MAUI = Microsoft.Maui.Controls.Shapes;

namespace TelemetryExporter.UI.CustomControls;

// Make Range slider Generic and initialize it from code behind.
// For example RangeSlider<T> where T : Struct (or something comparable)
// currently not possible due to the specific logic with date that are not compatible with other types.
public class RangeSlider : ContentView, INotifyPropertyChanged
{
    private readonly MAUI.Path startPoint;
    private readonly MAUI.Path endPoint;

    private DateTime startValue;
    private DateTime endValue;

    private double accumolatedX = 0;
    private double accumolatedXEnd = 0;

    private double startPercentage = 0;
    private double endPercentage = 1;

    private readonly MAUI.Rectangle selectedRange;

    public event RangeSliderChangedEventHandler<DateTime>? OnSliderValuesChanged;

    public RangeSlider()
    {
        // code in constructor should be moved into XAML
        // https://learn.microsoft.com/en-us/dotnet/maui/xaml/runtime-load?view=net-maui-8.0
        PanGestureRecognizer panGesture = new();
        panGesture.PanUpdated += OnPanUpdated;
        PanGestureRecognizer endPanGesture = new();
        endPanGesture.PanUpdated += EndPointOnPanUpdated;

        startPoint = new MAUI.Path()
        {
            WidthRequest = 20,
            HeightRequest = 60,
            Fill = Colors.Black,
            Stroke = Colors.Black,
            StrokeThickness = 2,
            Data = (MAUI.Geometry?)new MAUI.PathGeometryConverter()
                .ConvertFromInvariantString("M0,0 L0,60 20,60 20,45 0,20 Z")
        };

        endPoint = new MAUI.Path()
        {
            WidthRequest = 20,
            HeightRequest = 60,
            Fill = Colors.Black,
            Stroke = Colors.Black,
            StrokeThickness = 2,
            Data = (MAUI.Geometry?)new MAUI.PathGeometryConverter()
                .ConvertFromInvariantString("M18,0 L18,60 0,60 0,45 18,20 18,0 Z")
        };

        selectedRange = new MAUI.Rectangle()
        {
            MinimumHeightRequest = 20,
            Fill = Colors.Blue,
        };

        MAUI.Rectangle selectedRangeBoundaries = new()
        {
            MinimumHeightRequest = selectedRange.MinimumHeightRequest,
            Stroke = Colors.LightBlue,
            StrokeThickness = 3
        };

        startPoint.GestureRecognizers.Add(panGesture);
        endPoint.GestureRecognizers.Add(endPanGesture);

        AbsoluteLayout.SetLayoutBounds(startPoint, new Rect(0, 0, startPoint.Width, startPoint.Height));
        AbsoluteLayout.SetLayoutBounds(endPoint, new Rect(0, 0, endPoint.Width, endPoint.Height));

        AbsoluteLayout.SetLayoutFlags(selectedRangeBoundaries, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.WidthProportional);
        AbsoluteLayout.SetLayoutBounds(selectedRangeBoundaries, new Rect(0, 0, 1, selectedRangeBoundaries.MinimumHeightRequest));

        Content = new AbsoluteLayout
        {
            Children = {
                selectedRangeBoundaries, selectedRange, startPoint, endPoint
            }
        };

        // Events are subscribed in RangeSliderBehavior that depends on specific platform (Mac/Windows).
        // this.Loaded += OnContentLoaded;
        // this.SizeChanged += OnContentSizeChanged;
    }

    public DateTime MinValue { get; private set; }

    public DateTime MaxValue { get; private set; }

    private double EndPointWidth => endPoint.Width > 0 ? endPoint.Width : endPoint.WidthRequest;

    public DateTime StartValue
    {
        get => startValue;
        private set
        {
            startValue = value;
            OnPropertyChanged(nameof(StartValue));
            RangeSliderChangedEventArgs<DateTime> eventArgs = new()
            {
                StartValuePercentage = startPercentage,
                EndValuePercentage = endPercentage,
                StartValue = startValue,
                EndValue = endValue,
            };

            OnSliderValuesChanged?.Invoke(this, eventArgs);
        }
    }

    public DateTime EndValue
    {
        get => endValue;
        private set
        {
            endValue = value;
            OnPropertyChanged(nameof(EndValue));
            RangeSliderChangedEventArgs<DateTime> eventArgs = new()
            {
                StartValuePercentage = startPercentage,
                EndValuePercentage = endPercentage,
                StartValue = startValue,
                EndValue = endValue,
            };

            OnSliderValuesChanged?.Invoke(this, eventArgs);
        }
    }

    public void InitializeMinMax(DateTime min, DateTime max)
    {
        if (max == min || min > max)
        {
            throw new ArgumentException($"{nameof(max)} should be greater than {nameof(min)}", nameof(min));
        }

        if (min == new DateTime() && max == new DateTime())
        {
            throw new InvalidOperationException("Min/Max ranges already initialized");
        }

        StartValue = MinValue = min;
        EndValue = MaxValue = max;
    }

    // unfortunately https://github.com/dotnet/maui/issues/15576
    // could be fixed with: https://stackoverflow.com/questions/28472205/c-sharp-event-debounce
    public void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Running:
                if (Content.Width <= EndPointWidth)
                {
                    break;
                }

                double value = Math.Clamp(accumolatedX + e.TotalX, 0, accumolatedXEnd);
                startPoint.TranslationX = value;
                // SetLayoutBounds has some strange behavior
                // AbsoluteLayout.SetLayoutBounds(startPoint, new Rect(value, 0, startPoint.WidthRequest, startPoint.HeightRequest));
                AbsoluteLayout.SetLayoutBounds(selectedRange, new Rect(value, 0, EndPointWidth + accumolatedXEnd - value, selectedRange.Height));

                startPercentage = value / Content.Width;
                StartValue = new DateTime((long)(MinValue.Ticks + ((MaxValue.Ticks - MinValue.Ticks) * startPercentage)));
                break;

            case GestureStatus.Completed:
                accumolatedX = startPoint.TranslationX;

                break;
            case GestureStatus.Canceled:
                break;
        }
    }

    public void EndPointOnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Running:
                double boundsX = Content.Width;
                if (boundsX <= EndPointWidth)
                {
                    break;
                }

                double value = Math.Clamp(accumolatedXEnd + e.TotalX, accumolatedX, boundsX - EndPointWidth);
                
                endPoint.TranslationX = value;

                AbsoluteLayout.SetLayoutBounds(selectedRange, new Rect(accumolatedX, 0, EndPointWidth + value - accumolatedX, selectedRange.Height));

                // need to add the end slider width because it's pointer is at the right side.
                endPercentage = (value + EndPointWidth) / boundsX;
                EndValue = new DateTime((long)(MinValue.Ticks + ((MaxValue.Ticks - MinValue.Ticks) * endPercentage)));
                break;

            case GestureStatus.Completed:
                accumolatedXEnd = endPoint.TranslationX;

                break;
            case GestureStatus.Canceled:
                break;
        }
    }

    public void OnContentSizeChanged(object? sender, EventArgs e)
    {
        CalculateRangeStartEndPoints();
    }

    public void OnContentLoaded(object? sender, EventArgs e)
    {
        CalculateRangeStartEndPoints();
    }

    private void CalculateRangeStartEndPoints()
    {
        if (this.Window == null || this.Content == null || this.Content.Width <= 0)
        {
            return;
        }

        double width = Content.Width;
        double endWidth = Math.Min(EndPointWidth, width);

        // The end percentage is measured at the right edge of the handle.
        // Clamp only the display positions so a narrow window doesn't change the selection.
        accumolatedXEnd = Math.Clamp(width * endPercentage - endWidth, 0, width - endWidth);
        accumolatedX = Math.Clamp(width * startPercentage, 0, accumolatedXEnd);
        startPoint.TranslationX = accumolatedX;
        endPoint.TranslationX = accumolatedXEnd;

        AbsoluteLayout.SetLayoutBounds(selectedRange, new Rect(accumolatedX, 0,
            accumolatedXEnd + endWidth - accumolatedX, selectedRange.MinimumHeightRequest));
    }
}