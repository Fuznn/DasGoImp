using DasGoImp.Data;
using DasGoImp.Services;

namespace DasGoImp;

public partial class QaPage : ContentPage
{
    private readonly HashSet<string> _likingPostIds = new(StringComparer.Ordinal);
    private List<QaPost> _posts = [];
    private bool _isLoading;
    private bool _hasLoadedOnce;
    private bool _isNavigating;

    public QaPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPostsAsync();
    }

    private async Task LoadPostsAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;
        var showSkeleton = !_hasLoadedOnce || _posts.Count == 0;
        if (showSkeleton)
        {
            PostList.IsVisible = false;
            FeedSkeleton.IsLoading = true;
        }

        try
        {
            var posts = await AppDataServices.Qa.GetPostsAsync(AuthService.CurrentUser?.Id);
            _posts = [.. posts];
            _hasLoadedOnce = true;
            RefreshFilteredPosts();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to load posts", ex.Message, "OK");
        }
        finally
        {
            PostList.IsVisible = true;
            FeedSkeleton.IsLoading = false;
            _isLoading = false;
        }
    }

    private void OnPostSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        RefreshFilteredPosts(e.NewTextValue);
    }

    private async void OnAddPostClicked(object? sender, EventArgs e)
    {
        var addPostPage = new AddPostPage();
        addPostPage.PostSubmitted += post =>
        {
            _posts.Insert(0, post);
            RefreshFilteredPosts();
        };

        await Navigation.PushModalAsync(addPostPage);
    }

    private void RefreshFilteredPosts(string? overrideQuery = null)
    {
        var query = (overrideQuery ?? PostSearchBar.Text)?.Trim() ?? string.Empty;
        PostList.ItemsSource = string.IsNullOrEmpty(query)
            ? _posts.ToList()
            : _posts.Where(post => post.SearchText.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private async void OnLikeClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: QaPost post })
            return;

        if (!_likingPostIds.Add(post.Id))
            return;

        try
        {
            var userId = AuthService.CurrentUser?.Id ?? "guest";
            var (isLiked, likesCount) = await AppDataServices.Qa.ToggleLikeAsync(post.Id, userId);
            post.UpdateLikeState(isLiked, likesCount);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to update like", ex.Message, "OK");
        }
        finally
        {
            _likingPostIds.Remove(post.Id);
        }
    }

    private async void OnPostOptionsClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: QaPost post } || !post.IsOwnedByCurrentUser)
            return;

        var action = await DisplayActionSheet("Post Options", "Cancel", "Delete Post", "Edit Post");
        if (action == "Edit Post")
        {
            var editPage = new AddPostPage(post);
            editPage.PostUpdated += _ => RefreshFilteredPosts();
            await Navigation.PushModalAsync(editPage);
        }
        else if (action == "Delete Post")
        {
            await ConfirmAndDeletePostAsync(post);
        }
    }

    private async Task ConfirmAndDeletePostAsync(QaPost post)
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
            var deleted = await AppDataServices.Qa.DeletePostAsync(post.Id, userId);
            if (deleted)
            {
                _posts.RemoveAll(p => string.Equals(p.Id, post.Id, StringComparison.Ordinal));
                RefreshFilteredPosts();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to delete post", ex.Message, "OK");
        }
    }

    private async void OnPostTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is QaPost post)
            await OpenThreadAsync(post, focusCommentInput: false);
    }

    private async void OnCommentButtonClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: QaPost post })
            await OpenThreadAsync(post, focusCommentInput: true);
    }

    private async Task OpenThreadAsync(QaPost post, bool focusCommentInput)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;
        try
        {
            var threadPage = new QaPostThreadPage(post, focusCommentInput);
            threadPage.PostDeleted += postId =>
            {
                _posts.RemoveAll(p => string.Equals(p.Id, postId, StringComparison.Ordinal));
                RefreshFilteredPosts();
            };

            await Navigation.PushAsync(threadPage);
        }
        finally
        {
            _isNavigating = false;
        }
    }
}
