using DasGoImp.Data;
using DasGoImp.Services;

namespace DasGoImp;

public partial class QaPostThreadPage
{
    private readonly HashSet<string> _votingCommentIds = new(StringComparer.Ordinal);

    private void OnReplyCommentClicked(object? sender, QaComment comment)
    {
        EnterReplyMode(comment);
    }

    private async void OnLikeCommentClicked(object? sender, QaComment comment)
        => await VoteCommentAsync(comment, CommentVoteState.Liked);

    private async void OnDislikeCommentClicked(object? sender, QaComment comment)
        => await VoteCommentAsync(comment, CommentVoteState.Disliked);

    private async Task VoteCommentAsync(QaComment comment, CommentVoteState desiredVote)
    {
        if (!_votingCommentIds.Add(comment.Id))
            return;

        try
        {
            var userId = AuthService.CurrentUser?.Id ?? "guest";
            var (userVote, voteScore) = await AppDataServices.Qa.VoteCommentAsync(
                _post.Id,
                comment.Id,
                userId,
                desiredVote);
            comment.UpdateVoteState(userVote, voteScore);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to update vote", ex.Message, "OK");
        }
        finally
        {
            _votingCommentIds.Remove(comment.Id);
        }
    }

    private async void OnCommentOptionsClicked(object? sender, QaComment comment)
    {
        if (!comment.IsOwnedByCurrentUser)
            return;

        var action = await DisplayActionSheet("Comment Options", "Cancel", "Delete Comment", "Edit Comment");
        if (action == "Edit Comment")
        {
            EnterEditMode(comment);
        }
        else if (action == "Delete Comment")
        {
            await ConfirmAndDeleteCommentAsync(comment);
        }
    }

    private void EnterReplyMode(QaComment comment)
    {
        _editingComment = null;
        _replyingToComment = comment;
        ComposerBanner.IsVisible = true;
        ComposerBannerLabel.Text = $"Replying to {comment.Author}";
        CommentEntry.Placeholder = $"Reply to {comment.Author}...";
        SendButton.Text = "Reply";
        CommentEntry.Focus();
    }

    private void EnterEditMode(QaComment comment)
    {
        _replyingToComment = null;
        _editingComment = comment;
        ComposerBanner.IsVisible = true;
        ComposerBannerLabel.Text = "Editing comment";
        CommentEntry.Placeholder = "Write a comment...";
        CommentEntry.Text = comment.Body;
        SendButton.Text = "Save";
        CommentEntry.Focus();
    }

    private void ExitComposerMode()
    {
        _editingComment = null;
        _replyingToComment = null;
        ComposerBanner.IsVisible = false;
        CommentEntry.Placeholder = "Write a comment...";
        CommentEntry.Text = string.Empty;
        SendButton.Text = "Send";
    }

    private void OnCancelComposerModeClicked(object? sender, EventArgs e)
    {
        ExitComposerMode();
    }

    private async Task ConfirmAndDeleteCommentAsync(QaComment comment)
    {
        var confirm = await DisplayAlert(
            "Delete Comment",
            "Remove this comment?",
            "Delete",
            "Cancel");

        if (!confirm)
            return;

        if (ReferenceEquals(_editingComment, comment) || ReferenceEquals(_replyingToComment, comment))
            ExitComposerMode();

        try
        {
            var userId = AuthService.CurrentUser?.Id ?? "guest";
            var (deleted, commentsCount) = await AppDataServices.Qa.DeleteCommentAsync(_post.Id, comment.Id, userId);
            if (deleted)
            {
                _allComments.RemoveAll(c => string.Equals(c.Id, comment.Id, StringComparison.Ordinal));
                RebuildThreadedComments();
                _post.UpdateCommentsCount(Math.Min(commentsCount, _allComments.Count));
                UpdateCommentsHeader();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to delete comment", ex.Message, "OK");
        }
    }
}

