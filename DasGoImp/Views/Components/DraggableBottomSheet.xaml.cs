namespace DasGoImp.Views.Components;

public enum BottomSheetState
{
    Collapsed,
    Half,
    Expanded
}

public sealed class BottomSheetStateChangedEventArgs(BottomSheetState state, double visibleHeight) : EventArgs
{
    public BottomSheetState State { get; } = state;
    public double VisibleHeight { get; } = visibleHeight;
}

public partial class DraggableBottomSheet : ContentView
{
    public static readonly BindableProperty HeaderContentProperty = BindableProperty.Create(
        nameof(HeaderContent),
        typeof(View),
        typeof(DraggableBottomSheet),
        propertyChanged: (b, _, n) => ((DraggableBottomSheet)b).HeaderHost.Content = n as View);

    public static readonly BindableProperty BodyContentProperty = BindableProperty.Create(
        nameof(BodyContent),
        typeof(View),
        typeof(DraggableBottomSheet),
        propertyChanged: (b, _, n) => ((DraggableBottomSheet)b).BodyHost.Content = n as View);

    public static readonly BindableProperty ExpandedRatioProperty = BindableProperty.Create(
        nameof(ExpandedRatio),
        typeof(double),
        typeof(DraggableBottomSheet),
        0.86,
        propertyChanged: (b, _, _) => ((DraggableBottomSheet)b).RecalculateSnapPositions(animate: false));

    public static readonly BindableProperty HalfRatioProperty = BindableProperty.Create(
        nameof(HalfRatio),
        typeof(double),
        typeof(DraggableBottomSheet),
        0.62,
        propertyChanged: (b, _, _) => ((DraggableBottomSheet)b).RecalculateSnapPositions(animate: false));

    public static readonly BindableProperty CollapsedHeightProperty = BindableProperty.Create(
        nameof(CollapsedHeight),
        typeof(double),
        typeof(DraggableBottomSheet),
        104.0,
        propertyChanged: (b, _, _) => ((DraggableBottomSheet)b).RecalculateSnapPositions(animate: false));

    public static readonly BindableProperty InitialStateProperty = BindableProperty.Create(
        nameof(InitialState),
        typeof(BottomSheetState),
        typeof(DraggableBottomSheet),
        BottomSheetState.Half);

    private VisualElement? _observedParent;
    private bool _hasInitializedLayout;
    private double _expandedHeight = 520;
    private double _halfVisibleHeight = 360;
    private double _expandedY;
    private double _halfY = 160;
    private double _collapsedY = 416;
    private double _panStartY;
    private double _lastStepDelta;

    public DraggableBottomSheet()
    {
        InitializeComponent();
        CurrentState = InitialState;
    }

    public View? HeaderContent
    {
        get => (View?)GetValue(HeaderContentProperty);
        set => SetValue(HeaderContentProperty, value);
    }

    public View? BodyContent
    {
        get => (View?)GetValue(BodyContentProperty);
        set => SetValue(BodyContentProperty, value);
    }

    public double ExpandedRatio
    {
        get => (double)GetValue(ExpandedRatioProperty);
        set => SetValue(ExpandedRatioProperty, value);
    }

    public double HalfRatio
    {
        get => (double)GetValue(HalfRatioProperty);
        set => SetValue(HalfRatioProperty, value);
    }

    public double CollapsedHeight
    {
        get => (double)GetValue(CollapsedHeightProperty);
        set => SetValue(CollapsedHeightProperty, value);
    }

    public BottomSheetState InitialState
    {
        get => (BottomSheetState)GetValue(InitialStateProperty);
        set => SetValue(InitialStateProperty, value);
    }

    public BottomSheetState CurrentState { get; private set; }
    public double VisibleHeight { get; private set; }

    public event EventHandler<BottomSheetStateChangedEventArgs>? StateChanged;
    public event EventHandler<double>? VisibleHeightChanged;

    protected override void OnParentSet()
    {
        base.OnParentSet();
        if (_observedParent is not null)
            _observedParent.SizeChanged -= OnParentSizeChanged;

        _observedParent = Parent as VisualElement;
        if (_observedParent is not null)
        {
            _observedParent.SizeChanged += OnParentSizeChanged;
            RecalculateSnapPositions(animate: false);
        }
    }

    private void OnParentSizeChanged(object? sender, EventArgs e)
    {
        RecalculateSnapPositions(animate: false);
    }

    private void RecalculateSnapPositions(bool animate)
    {
        var parentHeight = _observedParent?.Height ?? 0;
        if (parentHeight <= 100)
            return;

        _expandedHeight = Math.Max(CollapsedHeight + 80, parentHeight * ExpandedRatio);
        _halfVisibleHeight = Math.Clamp(parentHeight * HalfRatio, CollapsedHeight + 40, _expandedHeight - 40);

        HeightRequest = _expandedHeight;
        _expandedY = 0;
        _halfY = _expandedHeight - _halfVisibleHeight;
        _collapsedY = _expandedHeight - CollapsedHeight;

        if (!_hasInitializedLayout)
        {
            _hasInitializedLayout = true;
            CurrentState = InitialState;
            var initialY = GetTargetY(CurrentState);
            ApplyTranslationY(initialY);
            BodyHost.Padding = new Thickness(0, 0, 0, Math.Max(0, initialY));
            ToggleChevron.Rotation = CurrentState == BottomSheetState.Collapsed ? 180 : 0;
            StateChanged?.Invoke(this, new BottomSheetStateChangedEventArgs(CurrentState, VisibleHeight));
            return;
        }

        SnapToState(CurrentState, animate);
    }

    private double GetTargetY(BottomSheetState state) => state switch
    {
        BottomSheetState.Expanded => _expandedY,
        BottomSheetState.Collapsed => _collapsedY,
        _ => _halfY
    };

    private void ApplyTranslationY(double translationY)
    {
        TranslationY = translationY;
        VisibleHeight = Math.Max(0, _expandedHeight - translationY);
        VisibleHeightChanged?.Invoke(this, VisibleHeight);
    }

    public void SnapToState(BottomSheetState state, bool animate = true)
    {
        this.AbortAnimation("SnapSheet");
        var targetY = GetTargetY(state);
        CurrentState = state;
        BodyHost.Padding = new Thickness(0, 0, 0, Math.Max(0, targetY));

        if (!animate || Math.Abs(TranslationY - targetY) < 0.5)
        {
            ApplyTranslationY(targetY);
            ToggleChevron.Rotation = state == BottomSheetState.Collapsed ? 180 : 0;
            StateChanged?.Invoke(this, new BottomSheetStateChangedEventArgs(state, VisibleHeight));
            return;
        }

        var anim = new Animation(ApplyTranslationY, TranslationY, targetY);
        anim.Commit(
            this,
            "SnapSheet",
            length: 220,
            easing: Easing.CubicOut,
            finished: (_, _) =>
            {
                ApplyTranslationY(targetY);
                StateChanged?.Invoke(this, new BottomSheetStateChangedEventArgs(state, VisibleHeight));
            });

        _ = ToggleChevron.RotateTo(state == BottomSheetState.Collapsed ? 180 : 0, 180, Easing.CubicOut);
    }

    private void OnDragZonePanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (!_hasInitializedLayout)
            return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                this.AbortAnimation("SnapSheet");
                _panStartY = TranslationY;
                _lastStepDelta = 0;
                break;

            case GestureStatus.Running:
#if ANDROID
                var candidateY = TranslationY + e.TotalY;
#else
                var candidateY = _panStartY + e.TotalY;
#endif
                var nextY = Math.Clamp(candidateY, _expandedY, _collapsedY);
                var stepDelta = nextY - TranslationY;
                if (Math.Abs(stepDelta) > 0.5)
                    _lastStepDelta = stepDelta;

                ApplyTranslationY(nextY);
                break;

            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                var targetState = DetermineSnapTarget(TranslationY - _panStartY, _lastStepDelta);
                SnapToState(targetState, animate: true);
                break;
        }
    }

    private BottomSheetState DetermineSnapTarget(double totalDisplacement, double lastStepDelta)
    {
        if (lastStepDelta > 3 || totalDisplacement > 48)
        {
            return TranslationY > (_halfY + _collapsedY) / 2.0 || CurrentState != BottomSheetState.Expanded
                ? (TranslationY <= _halfY - 24 ? BottomSheetState.Half : BottomSheetState.Collapsed)
                : BottomSheetState.Half;
        }

        if (lastStepDelta < -3 || totalDisplacement < -48)
        {
            return TranslationY < (_expandedY + _halfY) / 2.0 || CurrentState != BottomSheetState.Collapsed
                ? (TranslationY >= _halfY + 24 ? BottomSheetState.Half : BottomSheetState.Expanded)
                : BottomSheetState.Half;
        }

        var distExpanded = Math.Abs(TranslationY - _expandedY);
        var distHalf = Math.Abs(TranslationY - _halfY);
        var distCollapsed = Math.Abs(TranslationY - _collapsedY);

        if (distCollapsed <= distHalf && distCollapsed <= distExpanded)
            return BottomSheetState.Collapsed;
        if (distExpanded <= distHalf)
            return BottomSheetState.Expanded;
        return BottomSheetState.Half;
    }

    private void OnHandleTapped(object? sender, TappedEventArgs e) => ToggleCollapseState();

    private void OnToggleButtonTapped(object? sender, TappedEventArgs e) => ToggleCollapseState();

    private void ToggleCollapseState()
    {
        var next = CurrentState == BottomSheetState.Collapsed
            ? BottomSheetState.Half
            : BottomSheetState.Collapsed;
        SnapToState(next, animate: true);
    }
}

