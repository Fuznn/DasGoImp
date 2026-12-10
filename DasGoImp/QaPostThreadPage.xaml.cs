using System.Collections.ObjectModel;
using DasGoImp.Data;
using DasGoImp.Services;

namespace DasGoImp;

public partial class QaPostThreadPage : ContentPage
{
    private readonly QaPost _post;
    private readonly bool _focusCommentInput;
    private readonly List<QaComment> _allComments = [];
    private readonly ObservableCollection<QaComment> _comments = [];
    private QaComment? _editingComment;
    private QaComment? _replyingToComment;
    private bool _hasAppliedInitialFocus;
    private bool _isSubmitting;
    private bool _isLiking;

    public QaPostThreadPage(QaPost post, bool focusCommentInput = false)
    {
        InitializeComponent();
        _post = post ?? throw new ArgumentNullException(nameof(post));
        _focusCommentInput = focusCommentInput;

        PostCardContainer.BindingContext = _post;
        PostOptionsButton.IsVisible = _post.IsOwnedByCurrentUser;
        CommentsList.ItemsSource = _comments;
        UpdateCommentsHeader();
    }

    public event Action<string>? PostDeleted;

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
            var loaded = await AppDataServices.Qa.GetCommentsAsync(_post.Id, AuthService.CurrentUser?.Id);
            _allComments.Clear();
            _allComments.AddRange(loaded);
            RebuildThreadedComments();

            _post.UpdateCommentsCount(_allComments.Count);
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

    private void RebuildThreadedComments()
    {
        var ordered = QaCommentTreeBuilder.BuildThreadedList(_allComments);
        _comments.Clear();
        foreach (var item in ordered)
            _comments.Add(item);
    }

    private async void OnSendCommentClicked(object? sender, EventArgs e)
    {
        if (_isSubmitting)
            return;

        var body = CommentEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(body))
            return;

        var editingTarget = _editingComment;
        var replyTarget = _replyingToComment;
        _isSubmitting = true;
        SendButton.IsEnabled = false;
        SendButton.Text = "...";

        try
        {
            var userId = AuthService.CurrentUser?.Id ?? "guest";

            if (editingTarget is not null)
            {
                var updated = await AppDataServices.Qa.UpdateCommentAsync(_post.Id, editingTarget.Id, userId, body);
                editingTarget.UpdateBody(updated.Body, markEdited: true);
                ExitComposerMode();
            }
            else
            {
                var authorName = AuthService.CurrentDisplayUsername;
                var (comment, commentsCount) = await AppDataServices.Qa.AddCommentAsync(
                    _post.Id,
                    userId,
                    authorName,
                    body,
                    parentCommentId: replyTarget?.Id,
                    replyToAuthor: replyTarget?.Author);

                _allComments.Add(comment);
                RebuildThreadedComments();
                ExitComposerMode();

                _post.UpdateCommentsCount(Math.Max(commentsCount, _allComments.Count));
                UpdateCommentsHeader();
                CommentsList.ScrollTo(comment, position: ScrollToPosition.MakeVisible, animate: true);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                editingTarget is null ? "Unable to post comment" : "Unable to update comment",
                ex.Message,
                "OK");
        }
        finally
        {
            SendButton.Text = ResolveSendButtonText();
            SendButton.IsEnabled = true;
            _isSubmitting = false;
        }
    }

    private async void OnPostOptionsClicked(object? sender, EventArgs e)
    {
        if (!_post.IsOwnedByCurrentUser)
            return;

        var action = await DisplayActionSheet("Post Options", "Cancel", "Delete Post", "Edit Post");
        if (action == "Edit Post")
        {
            await Navigation.PushModalAsync(new AddPostPage(_post));
            return;
        }

        if (action == "Delete Post")
        {
            var confirm = await DisplayAlert(
                "Delete Post",
                "Delete this post and all of its comments? This cannot be undone.",
                "Delete",
                "Cancel");

            if (!confirm)
                return;

            try
            {
                var userId = AuthService.CurrentUser?.Id ?? "guest";
                var deleted = await AppDataServices.Qa.DeletePostAsync(_post.Id, userId);
                if (deleted)
                {
                    PostDeleted?.Invoke(_post.Id);
                    if (Navigation.NavigationStack.Count > 1)
                        await Navigation.PopAsync();
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Unable to delete post", ex.Message, "OK");
            }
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
        ExitComposerMode();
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
        var count = _post.Comments;
        CommentsHeaderLabel.Text = count == 0 ? "Comments" : $"Comments ({count})";
    }

    private string ResolveSendButtonText()
    {
        if (_editingComment is not null)
            return "Save";
        if (_replyingToComment is not null)
            return "Reply";
        return "Send";
    }
}
