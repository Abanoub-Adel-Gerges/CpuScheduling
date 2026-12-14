using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CpuScheduling.Models;
namespace CpuScheduling.Views;

public class GanttChart : StackPanel
{
    private static readonly Brush[] Palette = new[] { "#9FD3C7", "#FFD58A", "#B8C0FF", "#F7A8A8", "#C5E384", "#D7B5E8", "#8FD0F4", "#F5B98E" }
        .Select(c => (Brush)new BrushConverter().ConvertFromString(c)!).ToArray();

    public GanttChart() => Orientation = Orientation.Horizontal;

    public void Show(IReadOnlyList<Segment> segments)
    {
        Children.Clear();
        var ids = segments.Select(s => s.ProcessId).OfType<string>().Distinct().ToList();
        foreach (var s in segments)
        {
            double width = Math.Clamp((s.End - s.Start) * 18, 52, 600);
            var block = new StackPanel { Width = width };
            block.Children.Add(new Border
            {
                Height = 52, BorderBrush = Brushes.DimGray, BorderThickness = new Thickness(0.5),
                Background = s.ProcessId == null ? Brushes.Gainsboro : Palette[ids.IndexOf(s.ProcessId) % Palette.Length],
                ToolTip = $"{s.ProcessId ?? "Idle"}: {s.Start} to {s.End}",
                Child = new TextBlock
                {
                    Text = s.ProcessId == null ? "Idle" : s.Queue > 0 ? $"{s.ProcessId}\nQ{s.Queue}" : s.ProcessId,
                    TextAlignment = TextAlignment.Center, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            });
            var times = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 4, 0, 0) };
            times.Children.Add(new TextBlock { Text = s.Start.ToString() });
            if (s == segments[^1])
            {
                var end = new TextBlock { Text = s.End.ToString() };
                DockPanel.SetDock(end, Dock.Right);
                times.Children.Add(end);
            }
            block.Children.Add(times);
            Children.Add(block);
        }
    }

    public void Clear() => Children.Clear();
}
