using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AskVBC;

// Talks to Ollama (the "kitchen") running on this computer
public class OllamaService
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    private const string ChatUrl = "http://localhost:11434/api/chat";
    private const string ModelName = "qwen3.5:4b";

    // Days and months: the AI must never add these unless they are in the FAQ text
    private static readonly string[] RiskyWords =
    {
        "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday",
        "january", "february", "march", "april", "june", "july", "august",
        "september", "october", "november", "december",
        "pirmadien", "antradien", "trečiadien", "ketvirtadien", "penktadien", "šeštadien", "sekmadien",
        "sausio", "vasario", "kovo", "balandžio", "gegužės", "birželio", "liepos",
        "rugpjūčio", "rugsėjo", "spalio", "lapkričio", "gruodžio"
    };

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
                "If the text does not contain the exact answer, say where the student can find it. " +
                "Answer in one or two sentences.";

            var body = new
            {
                model = ModelName,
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

            using HttpResponseMessage response = await Http.PostAsJsonAsync(ChatUrl, body);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string json = await response.Content.ReadAsStringAsync();
            using JsonDocument doc = JsonDocument.Parse(json);
            string? answer = doc.RootElement.GetProperty("message").GetProperty("content").GetString();

            if (string.IsNullOrWhiteSpace(answer))
            {
                return null;
            }

            if (!LooksSafe(answer, faqAnswer, question))
            {
                return null;
            }

            return answer.Trim();
        }
        catch
        {
            // Ollama not installed, not running, too slow, or a bad reply: use the plain FAQ answer
            return null;
        }
    }

    // The safety net: did the AI add anything that is not in the FAQ text?
    private static bool LooksSafe(string answer, string faqAnswer, string question)
    {
        string answerLower = answer.ToLowerInvariant();
        string sourceLower = (faqAnswer + " " + question).ToLowerInvariant();

        // Far too long: the AI is rambling
        if (answer.Length > faqAnswer.Length * 3 + 100)
        {
            return false;
        }

        // Every number in the AI answer must also be in the source
        foreach (Match m in Regex.Matches(answerLower, @"\d+"))
        {
            if (!sourceLower.Contains(m.Value))
            {
                return false;
            }
        }

        // No day or month names that are not in the source
        foreach (string word in RiskyWords)
        {
            if (answerLower.Contains(word) && !sourceLower.Contains(word))
            {
                return false;
            }
        }

        return true;
    }
}