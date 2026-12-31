using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace DynamicIsland.App;

/// <summary>Bốn cột nhấp nhô báo đang phát nhạc. Đứng yên khi tạm dừng hoặc khi Windows tắt hiệu ứng.</summary>
public sealed class WaveBars : StackPanel
{
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(WaveBars), new(false, (d, _) => ((WaveBars)d).Update()));

    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }

    public WaveBars()
    {
        Orientation = Orientation.Horizontal;
        for (var i = 0; i < 4; i++)
            Children.Add(new Rectangle
            {
                Width = 3, Height = 14, RadiusX = 1.5, RadiusY = 1.5, Margin = new(1, 0, 1, 0),
                Fill = (Brush)Application.Current.FindResource("Accent"),
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new(0.5, 0.5), RenderTransform = new ScaleTransform(1, 0.3),
            });
        IsVisibleChanged += (_, _) => Update();
    }

    private void Update()
    {
        var run = IsActive && IsVisible && SystemParameters.ClientAreaAnimation;
        for (var i = 0; i < Children.Count; i++)
        {
            DoubleAnimation? wave = null;
            if (run)
            {
                wave = new(0.25, 1, TimeSpan.FromMilliseconds(380 + i * 90))
                {
                    AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase(),
                };
                Timeline.SetDesiredFrameRate(wave, 15); // đủ mượt cho 4 cột nhỏ, đỡ tốn CPU
            }
            ((Rectangle)Children[i]).RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, wave);
        }
    }
}
