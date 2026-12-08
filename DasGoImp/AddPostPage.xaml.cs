using DasGoImp.Data;
using DasGoImp.Services;

namespace DasGoImp;

public partial class AddPostPage : ContentPage
{
    private bool _isSubmitting;

    public AddPostPage()
    {
        InitializeComponent();
        PostingAsLabel.Text = $"Posting as {AuthService.CurrentDisplayUsername}";
    }

    public event Action<QaPost>? PostSubmitted;

    private async void OnPostClicked(object? sender, EventArgs e)
    {
        if (_isSubmitting)
            return;

        var title = TitleEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            await DisplayAlert("Add a title", "Enter a title for your post before submitting.", "OK");
            TitleEntry.Focus();
            return;
        }

        _isSubmitting = true;
        try
        {
            var body = BodyEditor.Text?.Trim() ?? string.Empty;
            var user = AuthService.CurrentUser;
            var userId = user?.Id ?? "guest";
            var authorName = AuthService.CurrentDisplayUsername;

            var created = await AppDataServices.Qa.CreatePostAsync(userId, authorName, title, body);
            PostSubmitted?.Invoke(created);
            await Navigation.PopModalAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to publish post", ex.Message, "OK");
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
