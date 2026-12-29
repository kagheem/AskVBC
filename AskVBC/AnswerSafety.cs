using System.Text.RegularExpressions;

namespace AskVBC;

// The safety net for every AI answer (Kie.ai and Ollama)
public static class AnswerSafety
{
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

    // Did the AI add anything that is not in the FAQ text?
    public static bool LooksSafe(string answer, string faqAnswer, string question)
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