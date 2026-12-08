using DasGoImp.Services;

namespace DasGoImp;

public partial class LoginPage : ContentPage
{
    private bool _isBusy;

    public LoginPage()
    {
        InitializeComponent();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        try
        {
            await Navigation.PopAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void OnEmailCompleted(object? sender, EventArgs e)
    {
        PasswordField.FocusInput();
    }

    private async void OnPasswordCompleted(object? sender, EventArgs e)
    {
        await AttemptLoginAsync();
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await AttemptLoginAsync();
    }

    private async Task AttemptLoginAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        LoginButton.IsEnabled = false;
        LoginButton.Text = "LOGGING IN...";
        try
        {
            HideError();
            var result = await AuthService.LoginAsync(EmailField.Text, PasswordField.Text);
            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                return;
            }

            App.NavigateToMainApp();
        }
        finally
        {
            LoginButton.Text = "LOG IN";
            LoginButton.IsEnabled = true;
            _isBusy = false;
        }
    }

    private async void OnForgotPasswordTapped(object? sender, TappedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        try
        {
            var initialEmail = EmailField.Text?.Trim() ?? string.Empty;
            var email = await DisplayPromptAsync(
                "Reset Password",
                "Enter your registered email address:",
                accept: "Send Link",
                cancel: "Cancel",
                placeholder: "example@gmail.com",
                keyboard: Keyboard.Email,
                initialValue: initialEmail);

            if (string.IsNullOrWhiteSpace(email))
            {
                return;
            }

            var resetResult = await AuthService.SendPasswordResetEmailAsync(email);
            if (!resetResult.Success)
            {
                await DisplayAlert("Reset Failed", resetResult.ErrorMessage, "OK");
                return;
            }

            EmailField.Text = email.Trim();
            PasswordField.Text = string.Empty;
            HideError();
            await DisplayAlert(
                "Password Reset Sent",
                "Check your email inbox (and spam folder) for a password reset link, then log in with your new password.",
                "OK");
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnSignUpLinkTapped(object? sender, TappedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        try
        {
            await Navigation.PushAsync(new SignUpPage());
            Navigation.RemovePage(this);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private void HideError()
    {
        ErrorLabel.Text = string.Empty;
        ErrorLabel.IsVisible = false;
    }
}
