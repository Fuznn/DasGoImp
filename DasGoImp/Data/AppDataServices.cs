using DasGoImp.Data.Firebase;
using DasGoImp.Services;

namespace DasGoImp.Data;

/// <summary>
/// Central registry for data repositories so local implementations can be swapped for a database backend.
/// </summary>
public static class AppDataServices
{
    static AppDataServices()
    {
        ConfigureFirebase();
    }

    public static ISavedRouteRepository SavedRoutes { get; private set; } = null!;
    public static IQaRepository Qa { get; private set; } = null!;

    public static void Configure(ISavedRouteRepository savedRoutes, IQaRepository qa)
    {
        SavedRoutes = savedRoutes ?? throw new ArgumentNullException(nameof(savedRoutes));
        Qa = qa ?? throw new ArgumentNullException(nameof(qa));
    }

    public static void ConfigureFirebase()
    {
        var firestore = new FirestoreRestClient(AuthService.GetValidIdTokenAsync);
        Configure(
            new FirebaseSavedRouteRepository(firestore),
            new FirebaseQaRepository(firestore));
    }
}
