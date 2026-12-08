using System.Collections.ObjectModel;
using DasGoImp.Data;
using DasGoImp.Services;

namespace DasGoImp;

public partial class QaPostThreadPage : ContentPage
{
    private readonly QaPost _post;
    private readonly bool _focusCommentInput;
    private readonly ObservableCollection<QaComment> _comments = [];
    private bool _hasAppliedInitialFocus;
    private bool _isSubmitting;
    private bool _isLiking;

    public QaPostThreadPage(QaPost post, bool focusCommentInput = false)
    {
        InitializeComponent();
        _post = post ?? throw new ArgumentNullException(nameof(post));
        _focusCommentInput = focusCommentInput;

        PostCardContainer.BindingContext = _post;
        PostBodyLabel.IsVisible = !string.IsNullOrWhiteSpace(_post.Body);
        CommentsList.ItemsSource = _comments;
        UpdateCommentsHeader();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var loadTask = LoadCommentsAsync();
        if (_focusCommentInput && !_hasAppliedInitialFocus)
        {
            _hasAppliedInitialFocus = true;
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(220), () => CommentEntry.Focus());
        }

        await loadTask;
    }

    private async Task LoadCommentsAsync()
    {
        SetLoading(true);
        try
        {
            var loaded = await AppDataServices.Qa.GetCommentsAsync(_post.Id);
            _comments.Clear();
            foreach (var item in loaded)
                _comments.Add(item);

            if (_comments.Count > _post.Comments)
                _post.UpdateCommentsCount(_comments.Count);

            UpdateCommentsHeader();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to load comments", ex.Message, "OK");
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnSendCommentClicked(object? sender, EventArgs e)
    {
        if (_isSubmitting)
            return;

        var body = CommentEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(body))
            return;

        _isSubmitting = true;
        SendButton.IsEnabled = false;
        SendButton.Text = "...";
        try
        {
            var userId = AuthService.CurrentUser?.Id ?? "guest";
            var authorName = AuthService.CurrentDisplayUsername;

            var (comment, commentsCount) = await AppDataServices.Qa.AddCommentAsync(
                _post.Id,
                userId,
                authorName,
                body);

            CommentEntry.Text = string.Empty;
            _comments.Add(comment);
            _post.UpdateCommentsCount(Math.Max(commentsCount, _comments.Count));
            UpdateCommentsHeader();

            CommentsList.ScrollTo(comment, position: ScrollToPosition.End, animate: true);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to post comment", ex.Message, "OK");
        }
        finally
        {
            SendButton.Text = "Send";
            SendButton.IsEnabled = true;
            _isSubmitting = false;
        }
    }

    private async void OnLikeClicked(object? sender, EventArgs e)
    {
        if (_isLiking)
            return;

        _isLiking = true;
        try
        {
            var userId = AuthService.CurrentUser?.Id ?? "guest";
            var (isLiked, likesCount) = await AppDataServices.Qa.ToggleLikeAsync(_post.Id, userId);
            _post.UpdateLikeState(isLiked, likesCount);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to update like", ex.Message, "OK");
        }
        finally
        {
            _isLiking = false;
        }
    }

    private void OnFocusCommentClicked(object? sender, EventArgs e)
    {
        CommentEntry.Focus();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
    }

    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        EmptyCommentsLabel.Text = isLoading
            ? "Loading comments..."
            : "No comments yet. Be the first to reply!";
    }

    private void UpdateCommentsHeader()
    {
        var count = Math.Max(_post.Comments, _comments.Count);
        CommentsHeaderLabel.Text = count == 0 ? "Comments" : $"Comments ({count})";
    }
}

