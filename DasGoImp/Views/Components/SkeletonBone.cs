using Microsoft.Maui.Controls.Shapes;

namespace DasGoImp.Views.Components;

/// <summary>
/// Rounded placeholder bone used inside skeleton loading layouts.
/// </summary>
public sealed class SkeletonBone : Border
{
    public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(
        nameof(CornerRadius),
        typeof(double),
        typeof(SkeletonBone),
        8.0,
        propertyChanged: (bindable, _, newValue) =>
        {
            var radius = (double)newValue;
            ((SkeletonBone)bindable).StrokeShape = new RoundRectangle { CornerRadius = (float)radius };
        });

    public SkeletonBone()
    {
        StrokeThickness = 0;
        BackgroundColor = Color.FromArgb("#E2E6EC");
        StrokeShape = new RoundRectangle { CornerRadius = 8 };
    }

    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}

