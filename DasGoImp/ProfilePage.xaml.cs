using DasGoImp.Services;

namespace DasGoImp;

public partial class ProfilePage : ContentPage
{
    private bool _isNavigating;

    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshAccountDetails();
    }

    private void RefreshAccountDetails()
    {
        var user = AuthService.CurrentUser;
        if (user is null)
        {
            AvatarLabel.Text = "♙";
            AvatarLabel.FontSize = 48;
            AvatarLabel.TextColor = Color.FromArgb("#929292");
            ProfileNameLabel.Text = "Guest profile";
            ProfileEmailLabel.Text = "Sign in to edit your profile and sync saved routes.";
            SignOutButton.Text = "Back to Landing";
            return;
        }

        AvatarLabel.Text = GetInitials(user.FullName);
        AvatarLabel.FontSize = 28;
        AvatarLabel.TextColor = Color.FromArgb("#F6A000");
        ProfileNameLabel.Text = user.FullName;
        ProfileEmailLabel.Text = user.Email;
        SignOutButton.Text = "Sign Out";
    }

    private static string GetInitials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return "U";
        }

        if (parts.Length == 1)
        {
            return char.ToUpperInvariant(parts[0][0]).ToString();
        }

        return string.Concat(
            char.ToUpperInvariant(parts[0][0]),
            char.ToUpperInvariant(parts[^1][0]));
    }

    private async void OnEditProfileClicked(object? sender, EventArgs e)
    {
        if (!AuthService.IsSignedIn)
        {
            await DisplayAlert("Sign in required", "Please sign in to edit your profile.", "OK");
            return;
        }

        if (_isNavigating)
            return;

        _isNavigating = true;
        try
        {
            await Navigation.PushAsync(new EditProfilePage());
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;
        try
        {
            await Navigation.PushAsync(new SettingsPage());
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async void OnSignOutClicked(object? sender, EventArgs e)
    {
        if (AuthService.IsSignedIn)
        {
            var confirm = await DisplayAlert(
                "Sign Out",
                "Are you sure you want to sign out?",
                "Sign Out",
                "Cancel");

            if (!confirm)
            {
                return;
            }
        }

        AuthService.SignOut();
        App.NavigateToLanding();
    }
}
