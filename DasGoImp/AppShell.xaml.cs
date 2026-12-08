namespace DasGoImp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(SetRoutePage), typeof(SetRoutePage));
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(RecommendRoutePage), typeof(RecommendRoutePage));
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(RideDetailsPage), typeof(RideDetailsPage));
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(EstimatedFarePage), typeof(EstimatedFarePage));
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(QaPostThreadPage), typeof(QaPostThreadPage));
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(EditProfilePage), typeof(EditProfilePage));
            Microsoft.Maui.Controls.Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
        }
    }
}
