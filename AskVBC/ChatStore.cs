using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AskVBC;

// One saved conversation, as shown in the "My chats" list
public class ChatSummary
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}

// One saved message inside a conversation
public class ChatMessage
{
    public string Role { get; set; } = "";       // "user" or "assistant"
    public string Content { get; set; } = "";
    public string? Source { get; set; }
}

// Saves and loads the student's chats in the Supabase database (tables "chats" and "messages").
// Every request carries the student's token, so Row Level Security only shows THEIR rows.
// All methods return null / false when something fails, so the chat itself keeps working.
public class ChatStore
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,   // UpdatedAt <-> updated_at
        PropertyNameCaseInsensitive = true
    };

    private readonly SupabaseAuth _auth;
    private readonly UserSession _session;

    public ChatStore(SupabaseAuth auth, UserSession session)
    {
        _auth = auth;
        _session = session;
    }

    // Newest conversations first
    public async Task<List<ChatSummary>?> ListChatsAsync()
    {
        string? json = await SendAsync(HttpMethod.Get,
            "chats?select=id,title,updated_at&order=updated_at.desc&limit=100", null);
        return json == null ? null : JsonSerializer.Deserialize<List<ChatSummary>>(json, JsonOptions);
    }

    // Creates a new conversation and returns its id
    public async Task<string?> CreateChatAsync(string title)
    {
        string? json = await SendAsync(HttpMethod.Post, "chats", new { title }, returnRow: true);
        if (json == null)
        {
            return null;
        }

        List<ChatSummary>? rows = JsonSerializer.Deserialize<List<ChatSummary>>(json, JsonOptions);
        return rows != null && rows.Count > 0 ? rows[0].Id : null;
    }

    public async Task<bool> AddMessageAsync(string chatId, string role, string content, string? source)
    {
        string? json = await SendAsync(HttpMethod.Post, "messages",
            new { chat_id = chatId, role, content, source });
        if (json == null)
        {
            return false;
        }

        // Move the conversation to the top of "My chats"
        await SendAsync(HttpMethod.Patch, "chats?id=eq." + Uri.EscapeDataString(chatId),
            new { updated_at = DateTime.UtcNow });
        return true;
    }

    public async Task<List<ChatMessage>?> LoadMessagesAsync(string chatId)
    {
        string? json = await SendAsync(HttpMethod.Get,
            "messages?select=role,content,source&order=id.asc&chat_id=eq." + Uri.EscapeDataString(chatId), null);
        return json == null ? null : JsonSerializer.Deserialize<List<ChatMessage>>(json, JsonOptions);
    }

    // Deletes a conversation; its messages are deleted with it ("on delete cascade")
    public async Task<bool> DeleteChatAsync(string chatId)
    {
        return await SendAsync(HttpMethod.Delete, "chats?id=eq." + Uri.EscapeDataString(chatId), null) != null;
    }

    // Sends one request to Supabase's database API. Returns the reply text, or null on failure.
    // If the token has expired (401), renews it once and tries again.
    private async Task<string?> SendAsync(HttpMethod method, string path, object? body, bool returnRow = false)
    {
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(method, _auth.Url + "/rest/v1/" + path);
                request.Headers.Add("apikey", _auth.PublicKey);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
                if (returnRow)
                {
                    request.Headers.Add("Prefer", "return=representation");
                }
                if (body != null)
                {
                    request.Content = JsonContent.Create(body);
                }

                using HttpResponseMessage response = await Http.SendAsync(request);

                if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 1)
                {
                    if (!await _auth.RefreshAsync(_session))
                    {
                        return null;
                    }
                    continue; // try again with the new token
                }

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                string text = await response.Content.ReadAsStringAsync();
                return text == "" ? "[]" : text;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return null; // no internet or a strange reply: the chat still works, it just isn't saved
            }
        }

        return null;
    }
}
