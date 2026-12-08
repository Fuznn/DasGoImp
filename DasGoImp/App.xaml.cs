namespace DasGoImp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(CreateLandingRootPage());
        }

        public static void NavigateToMainApp()
        {
            SetRootPage(new AppShell());
        }

        public static void NavigateToLanding()
        {
            SetRootPage(CreateLandingRootPage());
        }

        private static Page CreateLandingRootPage()
        {
            return new NavigationPage(new LandingPage());
        }

        private static void SetRootPage(Page page)
        {
            var app = Current;
            if (app is null || app.Windows.Count == 0)
            {
                return;
            }

            var window = app.Windows[0];
            if (window.Dispatcher.IsDispatchRequired)
            {
                window.Dispatcher.Dispatch(() => window.Page = page);
                return;
            }

            window.Page = page;
        }
    }
}