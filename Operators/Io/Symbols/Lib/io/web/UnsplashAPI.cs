#nullable enable
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace Lib.io.web;

/// <summary>
/// Searches photos on Unsplash (or lists a collection) with the user's own access key and outputs their URLs and
/// authors. The request runs in the background; its result is applied on the next update.
/// </summary>
[Guid("89162b9f-75f5-4d32-9d28-8259cf47cf58")]
public class UnsplashAPI : Instance<UnsplashAPI>
{
    [Output(Guid = "487C1FE8-5B7C-43FB-855D-CC2B3CA70566")]
    public readonly Slot<string> PhotoUrl = new();

    [Output(Guid = "99282081-C93A-4E12-B4A1-08062A762293")]
    public readonly Slot<string> PhotoAuthor = new();

    [Output(Guid = "B4C9E528-A173-4CE4-8EAF-77A05E004D5D")]
    public readonly Slot<List<string>> ResultList = new();

    public UnsplashAPI()
    {
        PhotoUrl.UpdateAction += Update;
        PhotoAuthor.UpdateAction += Update;
        ResultList.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        var search = Search.GetValue(context) ?? string.Empty;
        var collectionId = CollectionId.GetValue(context) ?? string.Empty;
        var triggerRequest = TriggerRequest.GetValue(context);

        if (triggerRequest && (search != _searchQuery || collectionId != _collectionId) && _request == null)
        {
            TriggerRequest.Value = false;
            TriggerRequest.TypedInputValue.Value = false;
            TriggerRequest.DirtyFlag.Invalidate();
            _searchQuery = search;
            _collectionId = collectionId;
            var perPage = Math.Clamp(MaxResultCount.GetValue(context), 1, MaxPhotosPerRequest);
            _request = RequestPhotosAsync(ApiToken.GetValue(context) ?? string.Empty, search, collectionId, perPage);
        }

        if (_request is { IsCompleted: true } request)
        {
            _request = null;
            if (request.IsCompletedSuccessfully && request.Result is { } photos)
            {
                _photos = photos;
                _urls = new List<string>(photos.Count);
                foreach (var photo in photos)
                    _urls.Add(photo.Url);

                ResultList.Value = _urls;
                _photoIndex = int.MinValue;
                Log.Debug($"Got {photos.Count} photos from Unsplash", this);
            }
        }

        var photoIndex = GetPhotoIndex.GetValue(context);
        if (photoIndex != _photoIndex && _photos.Count > 0)
        {
            _photoIndex = photoIndex;
            // Math.Abs throws for int.MinValue
            var photo = _photos[(int)((uint)photoIndex % (uint)_photos.Count)];
            PhotoAuthor.Value = photo.Author;
            PhotoUrl.Value = photo.Url;
        }
    }

    /// <summary>
    /// Fetches one page of photos: the collection if an id is given, otherwise the search results. Returns null and
    /// logs the reason if the request fails. Invalidates the outputs when done, so the next update applies the result.
    /// </summary>
    private async Task<List<Photo>?> RequestPhotosAsync(string accessKey, string search, string collectionId, int perPage)
    {
        try
        {
            var url = string.IsNullOrEmpty(collectionId)
                          ? $"{ApiUrl}/search/photos?query={Uri.EscapeDataString(search)}&page=1&per_page={perPage}"
                          : $"{ApiUrl}/collections/{Uri.EscapeDataString(collectionId)}/photos?page=1&per_page={perPage}";
            using var message = new HttpRequestMessage(HttpMethod.Get, url);
            message.Headers.Authorization = new AuthenticationHeaderValue("Client-ID", accessKey);
            message.Headers.Add("Accept-Version", "v1");

            using var response = await _http.SendAsync(message);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                Log.Warning($"Unsplash request failed ({(int)response.StatusCode} {response.ReasonPhrase}). Check the ApiToken (an Unsplash access key).", this);
                return null;
            }

            using var json = JsonDocument.Parse(body);
            // A search returns { "results": [...] }, a collection the list of photos itself
            var list = json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("results", out var results)
                           ? results
                           : json.RootElement;

            var photos = new List<Photo>();
            foreach (var item in list.EnumerateArray())
            {
                if (!item.TryGetProperty("urls", out var urls) || !urls.TryGetProperty("regular", out var regular))
                    continue;

                var author = item.TryGetProperty("user", out var user) && user.TryGetProperty("name", out var name) ? name.GetString() : null;
                photos.Add(new Photo(regular.GetString() ?? string.Empty, author ?? string.Empty));
            }

            return photos;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            Log.Warning($"Unsplash request failed: {e.Message}", this);
            return null;
        }
        finally
        {
            ResultList.DirtyFlag.Invalidate();
            PhotoUrl.DirtyFlag.Invalidate();
            PhotoAuthor.DirtyFlag.Invalidate();
        }
    }

    private readonly record struct Photo(string Url, string Author);

    [Input(Guid = "6D3F829B-C64E-45F2-9E8D-3844F4864C3A")]
    public readonly InputSlot<int> GetPhotoIndex = new();

    [Input(Guid = "8F164AA3-962A-4B08-970E-CB730CA10F9B")]
    public readonly InputSlot<string> ApiToken = new();

    [Input(Guid = "8F879A22-186D-45C3-B30C-AF909CC8E609")]
    public readonly InputSlot<bool> TriggerRequest = new();

    [Input(Guid = "6EE4BE4B-E0E9-40AA-AFEC-088B425791F1")]
    public readonly InputSlot<string> Search = new();

    [Input(Guid = "A506693E-2859-4D9D-AB85-0A0F51CC2DA9")]
    public readonly InputSlot<string> CollectionId = new();

    [Input(Guid = "B3B90281-2D2A-4D79-8A0D-5D902CFAAA35")]
    public readonly InputSlot<int> MaxResultCount = new(100);

    /** The Unsplash API returns at most this many photos per page. */
    private const int MaxPhotosPerRequest = 30;

    private const string ApiUrl = "https://api.unsplash.com";

    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };

    private Task<List<Photo>?>? _request;
    private List<Photo> _photos = [];
    private List<string> _urls = [];
    private string _searchQuery = string.Empty;
    private string _collectionId = string.Empty;
    private int _photoIndex = int.MinValue;
}
