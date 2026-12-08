using DasGoImp.Services;

namespace DasGoImp;

public partial class EditProfilePage : ContentPage
{
    private bool _isBusy;

    public EditProfilePage()
    {
        InitializeComponent();
        LoadAccountInfo();
    }

    private void LoadAccountInfo()
    {
        var user = AuthService.CurrentUser;
        if (user is null)
            return;

        FullNameEntry.Text = user.FullName;
        EmailValueLabel.Text = user.Email;
        PreviewEmailLabel.Text = user.Email;
        UpdateLivePreview(user.FullName, user.Email);
    }

    private void OnFullNameTextChanged(object? sender, TextChangedEventArgs e)
    {
        var email = AuthService.CurrentUser?.Email ?? string.Empty;
        UpdateLivePreview(e.NewTextValue, email);
    }

    private void UpdateLivePreview(string? fullName, string email)
    {
        var baseName = !string.IsNullOrWhiteSpace(fullName) ? fullName.Trim() : email.Trim();
        PreviewHandleLabel.Text = string.IsNullOrWhiteSpace(baseName)
            ? "u/Guest"
            : baseName.StartsWith("u/", StringComparison.OrdinalIgnoreCase)
                ? baseName
                : $"u/{baseName}";

        AvatarInitialsLabel.Text = ComputeInitials(fullName);
    }

    private static string ComputeInitials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "U";

        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return "U";
        if (parts.Length == 1)
            return char.ToUpperInvariant(parts[0][0]).ToString();

        return string.Concat(
            char.ToUpperInvariant(parts[0][0]),
            char.ToUpperInvariant(parts[^1][0]));
    }

    private async void OnSaveProfileClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        SaveProfileButton.IsEnabled = false;
        SaveProfileButton.Text = "SAVING...";
        HideError(ProfileErrorLabel);

        try
        {
            var result = await ProfileService.UpdateFullNameAsync(FullNameEntry.Text);
            if (!result.Success)
            {
                ShowError(ProfileErrorLabel, result.ErrorMessage);
                return;
            }

            await DisplayAlert("Profile Updated", "Your display name has been saved.", "OK");
        }
        finally
        {
            SaveProfileButton.Text = "SAVE CHANGES";
            SaveProfileButton.IsEnabled = true;
            _isBusy = false;
        }
    }

    private async void OnUpdatePasswordClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        UpdatePasswordButton.IsEnabled = false;
        UpdatePasswordButton.Text = "UPDATING...";
        HideError(PasswordErrorLabel);

        try
        {
            var result = await ProfileService.ChangePasswordAsync(
                CurrentPasswordEntry.Text,
                NewPasswordEntry.Text,
                ConfirmPasswordEntry.Text);

            if (!result.Success)
            {
                ShowError(PasswordErrorLabel, result.ErrorMessage);
                return;
            }

            CurrentPasswordEntry.Text = string.Empty;
            NewPasswordEntry.Text = string.Empty;
            ConfirmPasswordEntry.Text = string.Empty;
            await DisplayAlert("Password Updated", "Your password has been changed.", "OK");
        }
        finally
        {
            UpdatePasswordButton.Text = "UPDATE PASSWORD";
            UpdatePasswordButton.IsEnabled = true;
            _isBusy = false;
        }
    }

    private async void OnSendResetEmailClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        var email = AuthService.CurrentUser?.Email;
        if (string.IsNullOrWhiteSpace(email))
        {
            await DisplayAlert("Unavailable", "No email address is linked to this session.", "OK");
            return;
        }

        _isBusy = true;
        try
        {
            var result = await AuthService.SendPasswordResetEmailAsync(email);
            if (!result.Success)
            {
                await DisplayAlert("Reset Failed", result.ErrorMessage, "OK");
                return;
            }

            await DisplayAlert(
                "Password Reset Sent",
                $"A password reset link was sent to {email}.",
                "OK");
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
    }

    private static void ShowError(Label label, string message)
    {
        label.Text = message;
        label.IsVisible = true;
    }

    private static void HideError(Label label)
    {
        label.Text = string.Empty;
        label.IsVisible = false;
    }
}

