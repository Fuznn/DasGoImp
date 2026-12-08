using DasGoImp.Services;

namespace DasGoImp;

public partial class LandingPage : ContentPage
{
    private static bool _hasAttemptedAutoRestore;
    private bool _isNavigating;

    public LandingPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_hasAttemptedAutoRestore || AuthService.IsSignedIn)
        {
            return;
        }

        _hasAttemptedAutoRestore = true;
        var restored = await AuthService.TryRestoreSessionAsync();
        if (restored)
        {
            App.NavigateToMainApp();
        }
    }

    private async void OnGetStartedClicked(object? sender, EventArgs e)
    {
        if (_isNavigating)
        {
            return;
        }

        _isNavigating = true;
        try
        {
            await Navigation.PushAsync(new SignUpPage());
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async void OnSignInClicked(object? sender, EventArgs e)
    {
        if (_isNavigating)
        {
            return;
        }

        _isNavigating = true;
        try
        {
            await Navigation.PushAsync(new LoginPage());
        }
        finally
        {
            _isNavigating = false;
        }
    }
}
