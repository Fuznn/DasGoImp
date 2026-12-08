using Microsoft.Maui.Storage;

namespace DasGoImp.Views;

public static class MapAssetLoader
{
    private static string? _cachedAssembledHtml;
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static async Task<HtmlWebViewSource> CreateWebViewSourceAsync()
    {
        if (_cachedAssembledHtml is null)
        {
            await Gate.WaitAsync();
            try
            {
                if (_cachedAssembledHtml is null)
                {
                    var html = await ReadRawTextAsync("home-map.html");
                    var mapLibreJs = await ReadRawTextAsync("map-maplibre.js");
                    var leafletJs = await ReadRawTextAsync("map-leaflet.js");

                    _cachedAssembledHtml = html
                        .Replace("/*__MAPLIBRE_ENGINE__*/", mapLibreJs)
                        .Replace("/*__LEAFLET_ENGINE__*/", leafletJs);
                }
            }
            finally
            {
                Gate.Release();
            }
        }

        return new HtmlWebViewSource
        {
            Html = _cachedAssembledHtml,
            BaseUrl = "https://localhost/"
        };
    }

    private static async Task<string> ReadRawTextAsync(string assetName)
    {
        await using var stream = await FileSystem.OpenAppPackageFileAsync(assetName);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
}

