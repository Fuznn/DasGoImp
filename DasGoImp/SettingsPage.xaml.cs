using DasGoImp.Data;
using DasGoImp.Routing;
using DasGoImp.Services;

namespace DasGoImp;

public partial class SettingsPage : ContentPage
{
    private bool _isInitializing;
    private bool _isBusy;

    public SettingsPage()
    {
        InitializeComponent();
        LoadCurrentSettings();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshCacheStatus();
    }

    private void LoadCurrentSettings()
    {
        _isInitializing = true;
        try
        {
            ApplyPassengerTypeVisuals(UserSettingsService.DefaultPassengerType);
            SnapRoadsSwitch.IsToggled = UserSettingsService.SnapRoutesToRoads;
            AutoLocateSwitch.IsToggled = UserSettingsService.AutoLocateOnStart;
            RefreshCacheStatus();
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private void OnPassengerTypeClicked(object? sender, EventArgs e)
    {
        var selected = sender switch
        {
            _ when ReferenceEquals(sender, StudentTypeButton) => PassengerClassification.Student,
            _ when ReferenceEquals(sender, PwdTypeButton) => PassengerClassification.Pwd,
            _ when ReferenceEquals(sender, SeniorTypeButton) => PassengerClassification.Senior,
            _ => PassengerClassification.Regular
        };

        UserSettingsService.DefaultPassengerType = selected;
        ApplyPassengerTypeVisuals(selected);
    }

    private void ApplyPassengerTypeVisuals(PassengerClassification classification)
    {
        var activeBg = Color.FromArgb("#F6A000");
        var inactiveBg = Color.FromArgb("#EAEAEA");
        var inactiveText = Color.FromArgb("#333333");

        void StyleButton(Button button, PassengerClassification target)
        {
            var isSelected = classification == target;
            button.BackgroundColor = isSelected ? activeBg : inactiveBg;
            button.TextColor = isSelected ? Colors.White : inactiveText;
        }

        StyleButton(RegularTypeButton, PassengerClassification.Regular);
        StyleButton(StudentTypeButton, PassengerClassification.Student);
        StyleButton(PwdTypeButton, PassengerClassification.Pwd);
        StyleButton(SeniorTypeButton, PassengerClassification.Senior);

        PassengerTypeHintLabel.Text = classification == PassengerClassification.Regular
            ? "Regular LTFRB jeepney fare will be used by default."
            : $"20% {classification} discount will be selected automatically in Estimated Fare.";
    }

    private void OnSnapRoadsToggled(object? sender, ToggledEventArgs e)
    {
        if (!_isInitializing)
            UserSettingsService.SnapRoutesToRoads = e.Value;
    }

    private void OnAutoLocateToggled(object? sender, ToggledEventArgs e)
    {
        if (!_isInitializing)
            UserSettingsService.AutoLocateOnStart = e.Value;
    }

    private void OnClearCacheClicked(object? sender, EventArgs e)
    {
        RoadGeometryService.ClearCache();
        RefreshCacheStatus();
    }

    private void RefreshCacheStatus()
    {
        var count = RoadGeometryService.CachedRouteCount;
        CacheStatusLabel.Text = count == 1
            ? "1 cached street segment in memory."
            : $"{count} cached street segments in memory.";
    }

    private async void OnClearSavedRoutesClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        var user = AuthService.CurrentUser;
        if (user is null)
        {
            await DisplayAlert("Sign in required", "Please sign in to manage your saved routes.", "OK");
            return;
        }

        var confirm = await DisplayAlert(
            "Clear Saved Routes",
            "Remove all saved routes from your account? This cannot be undone.",
            "Remove All",
            "Cancel");

        if (!confirm)
            return;

        _isBusy = true;
        ClearSavedRoutesButton.IsEnabled = false;
        ClearSavedRoutesButton.Text = "Clearing...";
        try
        {
            var routes = await AppDataServices.SavedRoutes.GetByUserAsync(user.Id);
            foreach (var item in routes)
                await AppDataServices.SavedRoutes.RemoveAsync(user.Id, item.Id);

            await RouteDataStore.RefreshSavedRoutesForCurrentUserAsync();
            await DisplayAlert("Saved Routes Cleared", "All saved routes have been removed.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to clear routes", ex.Message, "OK");
        }
        finally
        {
            ClearSavedRoutesButton.Text = "Clear All Saved Routes";
            ClearSavedRoutesButton.IsEnabled = true;
            _isBusy = false;
        }
    }

    private async void OnResetDefaultsClicked(object? sender, EventArgs e)
    {
        UserSettingsService.ResetToDefaults();
        LoadCurrentSettings();
        await DisplayAlert("Settings Reset", "Preferences have been restored to defaults.", "OK");
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
    }
}

