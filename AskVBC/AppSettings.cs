using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AskVBC;

public enum AiMode
{
    Off,      // plain FAQ answers only
    Ollama,   // only the local AI: nothing leaves this computer
    Kie,      // only the online AI
    Both      // Kie.ai first, Ollama as the backup
}

// The settings of one AI
public class AiProviderSettings
{
    public string Url { get; set; } = "";
    public string Model { get; set; } = "";
    public int TimeoutSeconds { get; set; }
    public bool UseInLithuanian { get; set; }
}

// Everything that can be changed in appsettings.json without rebuilding the app
public class AppSettings
{
    public AiMode AiMode { get; set; } = AiMode.Both;

    // How many earlier questions Kie.ai sees, so it understands "and for IT?". 0 = no memory
    public int RememberQuestions { get; set; } = 3;

    // These values are used when appsettings.json is missing or a line is left out
    public AiProviderSettings Kie { get; set; } = new AiProviderSettings
    {
        Url = "https://api.kie.ai/claude/v1/messages",
        Model = "claude-haiku-5-5",
        TimeoutSeconds = 20,
        UseInLithuanian = true
    };

    public AiProviderSettings Ollama { get; set; } = new AiProviderSettings
    {
        Url = "http://127.0.0.1:11434/api/chat",
        Model = "qwen3.5:4b",
        TimeoutSeconds = 15,
        UseInLithuanian = false      // keep false until the AI's Lithuanian is checked
    };

    public static AppSettings Load(string path)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            // Fill in the defaults above instead of replacing them
            PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate,
            Converters = { new JsonStringEnumConverter() }
        };

        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), options) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A missing or broken file: turn the AI off, so a typo never sends questions online
            Debug.WriteLine("appsettings.json could not be read, AI is off: " + ex.Message);
            return new AppSettings { AiMode = AiMode.Off };
        }
    }

    // The secret key comes from Windows, never from a file in this project
    public static string? ReadKieApiKey()
    {
        string? key = Environment.GetEnvironmentVariable("KIE_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            // Also finds a key that was added after Visual Studio was opened
            key = Environment.GetEnvironmentVariable("KIE_API_KEY", EnvironmentVariableTarget.User);
        }

        return string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    }
}
