using DasGoImp.Services;

namespace DasGoImp;

public partial class SignUpPage : ContentPage
{
    private bool _isBusy;

    public SignUpPage()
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

    private void OnFullNameCompleted(object? sender, EventArgs e)
    {
        EmailField.FocusInput();
    }

    private void OnEmailCompleted(object? sender, EventArgs e)
    {
        PasswordField.FocusInput();
    }

    private void OnPasswordCompleted(object? sender, EventArgs e)
    {
        ConfirmPasswordField.FocusInput();
    }

    private async void OnConfirmPasswordCompleted(object? sender, EventArgs e)
    {
        await AttemptSignUpAsync();
    }

    private async void OnSignUpClicked(object? sender, EventArgs e)
    {
        await AttemptSignUpAsync();
    }

    private async Task AttemptSignUpAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        SignUpButton.IsEnabled = false;
        SignUpButton.Text = "CREATING ACCOUNT...";
        try
        {
            HideError();
            var result = await AuthService.SignUpAsync(
                FullNameField.Text,
                EmailField.Text,
                PasswordField.Text,
                ConfirmPasswordField.Text);

            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                return;
            }

            App.NavigateToMainApp();
        }
        finally
        {
            SignUpButton.Text = "SIGN UP";
            SignUpButton.IsEnabled = true;
            _isBusy = false;
        }
    }

    private async void OnAlreadyHaveAccountTapped(object? sender, TappedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        try
        {
            await Navigation.PushAsync(new LoginPage());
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
