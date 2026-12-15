using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AskVBC;

// The student who is logged in right now
public class UserSession
{
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";

    // The "wristband" Supabase gives us after login. We show it on every
    // later request (for example when saving chats) to prove who we are.
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
}

// The answer from Supabase: either it worked, or a message for the student
public class AuthResult
{
    public bool Success { get; set; }
    public string ErrorCode { get; set; } = "";
    public UserSession? Session { get; set; }
}

// Talks to Supabase Auth (sign up, log in, log out) over the internet.
// Supabase keeps the passwords; this app never saves them.
public class SupabaseAuth
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    private readonly string _url;
    private readonly string _publicKey;

    public SupabaseAuth(SupabaseSettings settings)
    {
        _url = settings.Url.TrimEnd('/');
        _publicKey = settings.PublishableKey;
    }

    // Other services (like ChatStore) talk to the same Supabase project
    public string Url => _url;
    public string PublicKey => _publicKey;

    // The access token ("wristband") stops working after about 1 hour.
    // The refresh token lets us get a new one without asking for the password again.
    // Updates the session in place. Returns false if the student must log in again.
    public async Task<bool> RefreshAsync(UserSession session)
    {
        var result = await SendAsync("/auth/v1/token?grant_type=refresh_token",
            new { refresh_token = session.RefreshToken });
        if (!result.Ok)
        {
            return false;
        }

        JsonElement root = result.Json.RootElement;
        session.AccessToken = root.GetProperty("access_token").GetString() ?? "";
        session.RefreshToken = root.GetProperty("refresh_token").GetString() ?? session.RefreshToken;
        return session.AccessToken != "";
    }

    // Creates a new account. Supabase then emails a verification link.
    public async Task<AuthResult> SignUpAsync(string email, string password)
    {
        var result = await SendAsync("/auth/v1/signup", new { email, password });
        if (!result.Ok)
        {
            return Fail(result.ErrorCode);
        }

        // If the email already has a confirmed account, Supabase still says "ok"
        // (so strangers can't test which emails exist) but sends no identities.
        if (result.Json.RootElement.TryGetProperty("identities", out JsonElement ids)
            && ids.ValueKind == JsonValueKind.Array
            && ids.GetArrayLength() == 0)
        {
            return Fail("user_already_exists");
        }

        return new AuthResult { Success = true };
    }

    // Logs in with email and password. Fails until the email is verified.
    public async Task<AuthResult> LogInAsync(string email, string password)
    {
        var result = await SendAsync("/auth/v1/token?grant_type=password", new { email, password });
        if (!result.Ok)
        {
            return Fail(result.ErrorCode);
        }

        JsonElement root = result.Json.RootElement;
        JsonElement user = root.GetProperty("user");

        return new AuthResult
        {
            Success = true,
            Session = new UserSession
            {
                UserId = user.GetProperty("id").GetString() ?? "",
                Email = user.GetProperty("email").GetString() ?? email,
                AccessToken = root.GetProperty("access_token").GetString() ?? "",
                RefreshToken = root.GetProperty("refresh_token").GetString() ?? ""
            }
        };
    }

    // Sends the verification email again (for example if it went to spam and expired)
    public async Task<AuthResult> ResendVerificationAsync(string email)
    {
        var result = await SendAsync("/auth/v1/resend", new { type = "signup", email });
        return result.Ok ? new AuthResult { Success = true } : Fail(result.ErrorCode);
    }

    // Ends the session on the Supabase side too
    public async Task LogOutAsync(UserSession session)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _url + "/auth/v1/logout");
            request.Headers.Add("apikey", _publicKey);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            using HttpResponseMessage _ = await Http.SendAsync(request);
        }
        catch
        {
            // No internet: the app forgets the session anyway, which is enough
        }
    }

    private static AuthResult Fail(string code)
    {
        return new AuthResult { Success = false, ErrorCode = code };
    }

    // One POST request to Supabase. Returns the reply as JSON, or an error code.
    private async Task<(bool Ok, string ErrorCode, JsonDocument Json)> SendAsync(string path, object body)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _url + path);
            request.Headers.Add("apikey", _publicKey);
            request.Content = JsonContent.Create(body);

            using HttpResponseMessage response = await Http.SendAsync(request);
            string text = await response.Content.ReadAsStringAsync();
            JsonDocument json = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text);

            if (response.IsSuccessStatusCode)
            {
                return (true, "", json);
            }

            // Supabase names the problem in "error_code", e.g. "invalid_credentials"
            string code = json.RootElement.TryGetProperty("error_code", out JsonElement c)
                ? c.GetString() ?? "unknown"
                : "unknown";
            return (false, code, json);
        }
        catch (HttpRequestException)
        {
            return (false, "no_connection", JsonDocument.Parse("{}"));
        }
        catch (TaskCanceledException)
        {
            return (false, "no_connection", JsonDocument.Parse("{}"));
        }
        catch (JsonException)
        {
            return (false, "unknown", JsonDocument.Parse("{}"));
        }
    }
}
