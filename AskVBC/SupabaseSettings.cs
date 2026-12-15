using System.Text.Json;

namespace AskVBC;

// The address of our Supabase project and its PUBLIC key, read from supabase.json.
// The publishable key is safe to ship in the app: Row Level Security protects the data.
// NEVER put the "secret" / "service_role" key in this file.
public class SupabaseSettings
{
    public string Url { get; set; } = "";
    public string PublishableKey { get; set; } = "";

    // True when the file still has the example values
    public bool IsFilledIn =>
        Url.StartsWith("https://") && !Url.Contains("YOUR-PROJECT")
        && PublishableKey.Length > 20 && !PublishableKey.Contains("YOUR-");

    public static SupabaseSettings Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "supabase.json");
        if (!File.Exists(path))
        {
            return new SupabaseSettings();
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<SupabaseSettings>(File.ReadAllText(path), options)
               ?? new SupabaseSettings();
    }
}
