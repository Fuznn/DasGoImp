using DasGoImp.Services;

namespace DasGoImp.Views.Components;

public partial class FareClassificationSelectorView : ContentView
{
    public event EventHandler<bool>? ClassificationChanged;

    public int SelectedIndex { get; private set; }
    public bool IsDiscounted => SelectedIndex != 0;

    public FareClassificationSelectorView()
    {
        InitializeComponent();
        Select((int)UserSettingsService.DefaultPassengerType);
    }

    public void Select(int index)
    {
        var clamped = Math.Clamp(index, 0, 3);
        SelectedIndex = clamped;

        var activeColor = Color.FromArgb("#F6A000");
        var inactiveColor = Color.FromArgb("#DFE3E8");

        RegularCardBorder.BackgroundColor = clamped == 0 ? activeColor : inactiveColor;
        StudentCardBorder.BackgroundColor = clamped == 1 ? activeColor : inactiveColor;
        PwdCardBorder.BackgroundColor = clamped == 2 ? activeColor : inactiveColor;
        SeniorCardBorder.BackgroundColor = clamped == 3 ? activeColor : inactiveColor;

        ClassificationChanged?.Invoke(this, IsDiscounted);
    }

    private void OnRegularTapped(object? sender, TappedEventArgs e) => Select(0);
    private void OnStudentTapped(object? sender, TappedEventArgs e) => Select(1);
    private void OnPwdTapped(object? sender, TappedEventArgs e) => Select(2);
    private void OnSeniorTapped(object? sender, TappedEventArgs e) => Select(3);
}
