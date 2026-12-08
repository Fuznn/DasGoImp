namespace DasGoImp.Views.Components;

public partial class AuthInputField : ContentView
{
    public static readonly BindableProperty LabelTextProperty = BindableProperty.Create(
        nameof(LabelText),
        typeof(string),
        typeof(AuthInputField),
        string.Empty,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field)
            {
                field.FieldLabel.Text = newValue as string ?? string.Empty;
            }
        });

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder),
        typeof(string),
        typeof(AuthInputField),
        string.Empty,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field)
            {
                field.InputEntry.Placeholder = newValue as string ?? string.Empty;
            }
        });

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(AuthInputField),
        string.Empty,
        BindingMode.TwoWay,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field && !field._isSyncingText)
            {
                field._isSyncingText = true;
                field.InputEntry.Text = newValue as string ?? string.Empty;
                field._isSyncingText = false;
            }
        });

    public static readonly BindableProperty IconSourceProperty = BindableProperty.Create(
        nameof(IconSource),
        typeof(string),
        typeof(AuthInputField),
        string.Empty,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field)
            {
                var source = newValue as string;
                field.LeadingIcon.Source = string.IsNullOrWhiteSpace(source) ? null : source;
            }
        });

    public static readonly BindableProperty IsPasswordFieldProperty = BindableProperty.Create(
        nameof(IsPasswordField),
        typeof(bool),
        typeof(AuthInputField),
        false,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field)
            {
                field.ApplyPasswordMode(newValue is true);
            }
        });

    public static readonly BindableProperty InputKeyboardProperty = BindableProperty.Create(
        nameof(InputKeyboard),
        typeof(Keyboard),
        typeof(AuthInputField),
        Keyboard.Default,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field && newValue is Keyboard keyboard)
            {
                field.InputEntry.Keyboard = keyboard;
            }
        });

    public static readonly BindableProperty ReturnTypeProperty = BindableProperty.Create(
        nameof(ReturnType),
        typeof(ReturnType),
        typeof(AuthInputField),
        ReturnType.Next,
        propertyChanged: (bindable, _, newValue) =>
        {
            if (bindable is AuthInputField field && newValue is ReturnType returnType)
            {
                field.InputEntry.ReturnType = returnType;
            }
        });

    private bool _isPasswordHidden = true;
    private bool _isSyncingText;

    public AuthInputField()
    {
        InitializeComponent();
        InputEntry.ReturnType = ReturnType.Next;
    }

    public event EventHandler? Completed;

    public string LabelText
    {
        get => (string)GetValue(LabelTextProperty);
        set => SetValue(LabelTextProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string IconSource
    {
        get => (string)GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public bool IsPasswordField
    {
        get => (bool)GetValue(IsPasswordFieldProperty);
        set => SetValue(IsPasswordFieldProperty, value);
    }

    public Keyboard InputKeyboard
    {
        get => (Keyboard)GetValue(InputKeyboardProperty);
        set => SetValue(InputKeyboardProperty, value);
    }

    public ReturnType ReturnType
    {
        get => (ReturnType)GetValue(ReturnTypeProperty);
        set => SetValue(ReturnTypeProperty, value);
    }

    public void FocusInput()
    {
        InputEntry.Focus();
    }

    private void ApplyPasswordMode(bool isPasswordField)
    {
        _isPasswordHidden = true;
        PasswordToggleButton.IsVisible = isPasswordField;
        PasswordToggleButton.Source = "auth_eye_off.svg";
        InputEntry.IsPassword = isPasswordField;
    }

    private void OnPasswordToggleClicked(object? sender, EventArgs e)
    {
        if (!IsPasswordField)
        {
            return;
        }

        _isPasswordHidden = !_isPasswordHidden;
        InputEntry.IsPassword = _isPasswordHidden;
        PasswordToggleButton.Source = _isPasswordHidden ? "auth_eye_off.svg" : "auth_eye.svg";
    }

    private void OnInputFocused(object? sender, FocusEventArgs e)
    {
        InputBorder.Stroke = Color.FromArgb("#F6A000");
        InputBorder.StrokeThickness = 1.5;
    }

    private void OnInputUnfocused(object? sender, FocusEventArgs e)
    {
        InputBorder.Stroke = Color.FromArgb("#BDBDBD");
        InputBorder.StrokeThickness = 1;
    }

    private void OnInputTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_isSyncingText)
        {
            return;
        }

        _isSyncingText = true;
        Text = e.NewTextValue ?? string.Empty;
        _isSyncingText = false;
    }

    private void OnInputCompleted(object? sender, EventArgs e)
    {
        Completed?.Invoke(this, EventArgs.Empty);
    }
}

