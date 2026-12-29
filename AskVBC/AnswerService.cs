using System.Diagnostics;

namespace AskVBC;

// Where the final answer came from
public enum AnswerSource { Kie, Ollama, PlainFaq, NotSure }

public record AnswerResult(AnswerSource Source, string? Text);

// Decides who answers: first Kie.ai, then Ollama, then the plain FAQ answer
public class AnswerService
{
    private readonly FaqService _faq;
    private readonly AppSettings _settings;
    private readonly KieService _kie;
    private readonly OllamaService _ollama;

    // The last few questions and answers. Kept in memory only, gone when the app closes
    private readonly List<ChatTurn> _history = new List<ChatTurn>();

    public AnswerService(FaqService faq, AppSettings settings, string? kieApiKey)
    {
        _faq = faq;
        _settings = settings;
        _kie = new KieService(settings.Kie, kieApiKey);
        _ollama = new OllamaService(settings.Ollama);
    }

    // "known" is the card to use when the student clicked a chip.
    public async Task<AnswerResult> AskAsync(string question, FaqEntry? known, bool lithuanian)
    {
        AnswerResult result = await FindAnswerAsync(question, known, lithuanian);
        Debug.WriteLine("Answered by: " + result.Source);
        Remember(question, result.Text ?? "(no answer found)");
        return result;
    }

    // Adds the newest question and drops the oldest ones
    private void Remember(string question, string answer)
    {
        _history.Add(new ChatTurn(question, answer));
        while (_history.Count > Math.Max(0, _settings.RememberQuestions))
        {
            _history.RemoveAt(0);
        }
    }

    private async Task<AnswerResult> FindAnswerAsync(string question, FaqEntry? known, bool lithuanian)
    {
        FaqEntry? card = known;

        // Step 1: Kie.ai picks the card and writes the answer
        if (IsAllowed(_settings.Kie, AiMode.Kie, lithuanian))
        {
            IReadOnlyList<FaqEntry> cards = known != null ? new[] { known } : _faq.Entries;
            // A clicked question is already complete, so it needs no memory
            IReadOnlyList<ChatTurn> history = known != null ? Array.Empty<ChatTurn>() : _history;
            KieResult kie = await _kie.AskAsync(question, cards, history, lithuanian);

            if (kie.Outcome == KieOutcome.NoCardFits && known == null)
            {
                // It read every card, so do not let the keyword search guess
                return new AnswerResult(AnswerSource.NotSure, null);
            }

            if (kie.Outcome == KieOutcome.Answered)
            {
                card = kie.Card!;
                if (AnswerSafety.LooksSafe(kie.Answer!, card.AnswerIn(lithuanian), question))
                {
                    return new AnswerResult(AnswerSource.Kie, kie.Answer);
                }

                // Right card, but unsafe wording: keep the card and go to the next step
                Debug.WriteLine("Kie.ai answer rejected by the safety check");
            }
        }

        // Kie.ai did not give us a card: search by keywords
        card ??= _faq.FindAnswer(question);
        if (card == null)
        {
            return new AnswerResult(AnswerSource.NotSure, null);
        }

        string faqAnswer = card.AnswerIn(lithuanian);

        // Step 2: Ollama makes the FAQ answer friendlier
        if (IsAllowed(_settings.Ollama, AiMode.Ollama, lithuanian))
        {
            string? rewritten = await _ollama.RewriteAsync(faqAnswer, question, lithuanian ? "Lithuanian" : "English");
            if (rewritten != null)
            {
                return new AnswerResult(AnswerSource.Ollama, rewritten);
            }
        }

        // Step 3: the plain FAQ answer
        return new AnswerResult(AnswerSource.PlainFaq, faqAnswer);
    }

    private bool IsAllowed(AiProviderSettings provider, AiMode mode, bool lithuanian)
    {
        bool switchedOn = _settings.AiMode == mode || _settings.AiMode == AiMode.Both;
        return switchedOn && (!lithuanian || provider.UseInLithuanian);
    }
}
