using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AskVBC;

public class FaqService
{
    // The list of all cards the app knows about
    public List<FaqEntry> Entries { get; private set; } = new List<FaqEntry>();

    // Opens faq.json and turns it into a list of cards
    public void Load()
    {
        // The file sits next to the running program
        string path = Path.Combine(AppContext.BaseDirectory, "faq.json");

        // Read all the text inside the file
        string json = File.ReadAllText(path);

        // Ignore the difference between big and small letters in names
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        // Turn the text into FaqEntry cards
        Entries = JsonSerializer.Deserialize<List<FaqEntry>>(json, options)
                  ?? new List<FaqEntry>();
    }

    // Finds the best card for the student's question, or null if nothing fits
    public FaqEntry? FindAnswer(string question)
    {
        List<string> words = Tokenize(question);
        if (words.Count == 0)
        {
            return null;
        }

        FaqEntry? best = null;
        int bestScore = 0;

        foreach (FaqEntry entry in Entries)
        {
            // Score: 3 for each question word that is one of the card's keywords,
            // 2 when it only matches with a typo
            List<string> keywords = entry.Keywords.Select(Normalize).ToList();
            int score = 0;
            foreach (string word in words.Distinct())
            {
                if (keywords.Contains(word))
                {
                    score += 3;
                }
                else if (keywords.Any(keyword => WordsMatch(word, keyword)))
                {
                    score += 2;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = entry;
            }
        }

        return best; // null when no keyword matched at all
    }

    // Lowercase, and remove accents: "Vizą" becomes "viza"
    private static string Normalize(string text)
    {
        string decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    // Splits a sentence into clean words, ignoring punctuation
    private static List<string> Tokenize(string text)
    {
        var words = new List<string>();
        var current = new StringBuilder();

        foreach (char c in Normalize(text))
        {
            if (char.IsLetterOrDigit(c))
            {
                current.Append(c);
            }
            else if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            words.Add(current.ToString());
        }

        return words;
    }

    // Do the student's word and the keyword match? Small typos are allowed in longer words
    private static bool WordsMatch(string word, string keyword)
    {
        if (word == keyword)
        {
            return true;
        }

        int allowed = keyword.Length >= 8 ? 2 : (keyword.Length >= 5 ? 1 : 0);
        if (allowed == 0)
        {
            return false;
        }

        if (Math.Abs(word.Length - keyword.Length) > allowed)
        {
            return false;
        }

        return EditDistance(word, keyword) <= allowed;
    }

    // Counts how many letter changes turn word a into word b
    private static int EditDistance(string a, string b)
    {
        int[] previous = new int[b.Length + 1];
        int[] current = new int[b.Length + 1];

        for (int j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (int i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(
                    Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + cost);
            }

            int[] swap = previous;
            previous = current;
            current = swap;
        }

        return previous[b.Length];
    }
}