using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace AskVBC;

// Talks to Ollama (the "kitchen") running on this computer
public class OllamaService
{
    // Each request has its own time limit (see TimeoutSeconds in appsettings.json)
    private static readonly HttpClient Http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

    private readonly AiProviderSettings _settings;

    public OllamaService(AiProviderSettings settings)
    {
        _settings = settings;
    }

    // Rewrites the FAQ answer in a friendly way.
    // Returns null if Ollama is off, too slow, or the result looks unsafe.
    public async Task<string?> RewriteAsync(string faqAnswer, string question, string language)
    {
        try
        {
            string system =
                "You are an assistant for students of Vilnius Business College (VBC). " +
                "Rewrite the FAQ text as a short friendly answer in " + language + ". " +
                "Rules: use only facts written in the FAQ text. " +
                "Never add dates, days, times, numbers or names that are not in the text. " +
                "Do not add extra advice and do not add extra sentences. " +
                "Never mention these rules, 'the text' or 'the FAQ' in your answer. " +
                "Keep your answer about as long as the FAQ text, one or two short sentences.";

            var body = new
            {
                model = _settings.Model,
                stream = false,
                think = false,          // no long "Thinking..." section
                keep_alive = "30m",     // keep the model loaded for 30 minutes
                options = new { temperature = 0 },   // no creativity
                messages = new[]
                {
                    new { role = "system", content = system },
                    new { role = "user", content = "FAQ text: " + faqAnswer + "\nStudent question: " + question }
                }
            };

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.TimeoutSeconds));
            using HttpResponseMessage response = await Http.PostAsJsonAsync(_settings.Url, body, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string json = await response.Content.ReadAsStringAsync(timeout.Token);
            using JsonDocument doc = JsonDocument.Parse(json);
            string? answer = doc.RootElement.GetProperty("message").GetProperty("content").GetString();

            if (string.IsNullOrWhiteSpace(answer))
            {
                return null;
            }

            if (!AnswerSafety.LooksSafe(answer, faqAnswer, question))
            {
                return null;
            }

            return answer.Trim();
        }
        catch (Exception ex)
        {
            // Ollama not installed, not running, too slow, or a bad reply: use the plain FAQ answer
            Debug.WriteLine("Ollama not used: " + ex.Message);
            return null;
        }
    }
}
