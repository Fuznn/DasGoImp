using DasGoImp.Data;
using DasGoImp.Services;

namespace DasGoImp;

public partial class AddPostPage : ContentPage
{
    private readonly QaPost? _editingPost;
    private bool _isSubmitting;

    public AddPostPage(QaPost? editingPost = null)
    {
        InitializeComponent();
        _editingPost = editingPost;
        PostingAsLabel.Text = $"Posting as {AuthService.CurrentDisplayUsername}";

        if (_editingPost is not null)
        {
            HeaderTitleLabel.Text = "EDIT POST";
            SubtitleLabel.Text = "Update your post";
            SubmitButton.Text = "Save Changes";
            TitleEntry.Text = _editingPost.Title;
            BodyEditor.Text = _editingPost.Body;
        }
    }

    public event Action<QaPost>? PostSubmitted;
    public event Action<QaPost>? PostUpdated;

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
        SubmitButton.IsEnabled = false;
        var originalButtonText = SubmitButton.Text;
        SubmitButton.Text = _editingPost is null ? "Posting..." : "Saving...";

        try
        {
            var body = BodyEditor.Text?.Trim() ?? string.Empty;
            var userId = AuthService.CurrentUser?.Id ?? "guest";

            if (_editingPost is not null)
            {
                var updated = await AppDataServices.Qa.UpdatePostAsync(_editingPost.Id, userId, title, body);
                _editingPost.UpdateContent(updated.Title, updated.Body, markEdited: true);
                PostUpdated?.Invoke(_editingPost);
            }
            else
            {
                var authorName = AuthService.CurrentDisplayUsername;
                var created = await AppDataServices.Qa.CreatePostAsync(userId, authorName, title, body);
                PostSubmitted?.Invoke(created);
            }

            await Navigation.PopModalAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                _editingPost is null ? "Unable to publish post" : "Unable to update post",
                ex.Message,
                "OK");
        }
        finally
        {
            SubmitButton.Text = originalButtonText;
            SubmitButton.IsEnabled = true;
            _isSubmitting = false;
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
