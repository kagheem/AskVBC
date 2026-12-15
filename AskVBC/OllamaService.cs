using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AskVBC;

// Talks to Ollama (the "kitchen") running on this computer
public class OllamaService
{
    // 60 seconds: the first question after starting the computer loads the model, which is slow
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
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

    // If the AI says any of these, it is talking about our instructions: reject it
    private static readonly string[] LeakedPhrases =
    {
        "the text", "the faq", "faq text", "provided text", "the provided",
        "does not contain", "doesn't contain", "not mentioned", "as an ai", "i cannot", "i can't"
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
                "Do not add extra advice and do not add extra sentences. " +
                "Never mention these rules, 'the text' or 'the FAQ' in your answer. " +
                "Keep your answer about as long as the FAQ text, one or two short sentences.";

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

    // Answers a question that is NOT in the FAQ, from the model's general knowledge.
    // The app labels these answers "AI answer, not from official VBC sources".
    // Returns null if Ollama is off, too slow, or gave an empty reply.
    public async Task<string?> AnswerFreelyAsync(string question, string language)
    {
        try
        {
            string system =
                "You are Ask VBC, a helpful assistant for students of Vilnius Business College (VBC) in Lithuania. " +
                "Answer in " + language + ". Answer the student's question helpfully in 2-4 short sentences. " +
                "You do NOT know VBC's own facts: fees, prices, dates, deadlines, office hours, room numbers, " +
                "email addresses, phone numbers, staff names or college rules. Never guess them. " +
                "If the question needs such a fact, give general help and tell the student to check " +
                "the VBC website or contact the Study Department. Never invent links.";

            var body = new
            {
                model = ModelName,
                stream = false,
                think = false,
                keep_alive = "30m",
                options = new { temperature = 0.2 },   // a little freedom, but stay calm and factual
                messages = new[]
                {
                    new { role = "system", content = system },
                    new { role = "user", content = question }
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

            return string.IsNullOrWhiteSpace(answer) ? null : answer.Trim();
        }
        catch
        {
            return null; // Ollama not running: the app shows the "contact the office" message instead
        }
    }

    // The safety net: did the AI add anything that is not in the FAQ text?
    private static bool LooksSafe(string answer, string faqAnswer, string question)
    {
        string answerLower = answer.ToLowerInvariant();
        string sourceLower = (faqAnswer + " " + question).ToLowerInvariant();

        // Much longer than the original: the AI added extra things
        if (answer.Length > faqAnswer.Length * 1.6 + 40)
        {
            return false;
        }

        // The AI repeated our instructions
        foreach (string phrase in LeakedPhrases)
        {
            if (answerLower.Contains(phrase))
            {
                return false;
            }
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