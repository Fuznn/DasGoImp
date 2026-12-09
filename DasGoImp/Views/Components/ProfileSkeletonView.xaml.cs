namespace DasGoImp.Views.Components;

public partial class ProfileSkeletonView : ContentView
{
    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading),
        typeof(bool),
        typeof(ProfileSkeletonView),
        false,
        propertyChanged: (bindable, _, newValue) =>
            ((ProfileSkeletonView)bindable).ShimmerContainer.IsLoading = (bool)newValue);

    public ProfileSkeletonView()
    {
        InitializeComponent();
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }
}

