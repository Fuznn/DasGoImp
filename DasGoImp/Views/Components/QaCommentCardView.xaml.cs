namespace DasGoImp.Views.Components;

public partial class QaCommentCardView : ContentView
{
    public QaCommentCardView()
    {
        InitializeComponent();
    }

    public event EventHandler<QaComment>? LikeClicked;
    public event EventHandler<QaComment>? DislikeClicked;
    public event EventHandler<QaComment>? ReplyClicked;
    public event EventHandler<QaComment>? OptionsClicked;

    private void OnLikeClicked(object? sender, EventArgs e)
    {
        if (BindingContext is QaComment comment)
            LikeClicked?.Invoke(this, comment);
    }

    private void OnDislikeClicked(object? sender, EventArgs e)
    {
        if (BindingContext is QaComment comment)
            DislikeClicked?.Invoke(this, comment);
    }

    private void OnReplyClicked(object? sender, EventArgs e)
    {
        if (BindingContext is QaComment comment)
            ReplyClicked?.Invoke(this, comment);
    }

    private void OnOptionsClicked(object? sender, EventArgs e)
    {
        if (BindingContext is QaComment comment)
            OptionsClicked?.Invoke(this, comment);
    }
}
