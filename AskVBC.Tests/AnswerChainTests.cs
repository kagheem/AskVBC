using System.Text.Json;

namespace AskVBC.Tests;

// Kie.ai first, then Ollama, then the plain FAQ answer
public sealed class AnswerChainTests : IDisposable
{
    private const string Question = "library hours";
    private const string GoodAnswer = "The library is open on Monday, Tuesday and Wednesday, 10:00-16:00.";
    private const string OllamaAnswer = "Sure! It is open on Monday, Tuesday and Wednesday.";

    private readonly FaqService _faq = TestData.LoadFaq();
    private readonly FaqEntry _library;
    private readonly FakeServer _kie = new FakeServer();
    private readonly FakeServer _ollama = new FakeServer();
    private readonly AppSettings _settings = new AppSettings { AiMode = AiMode.Both };

    public AnswerChainTests()
    {
        _library = TestData.Card(_faq, "library open");
        _kie.Reply = TestData.KieReply(_library.Id, GoodAnswer);
        _ollama.Reply = TestData.OllamaReply(OllamaAnswer);

        _settings.Kie.Url = _kie.Url;
        _settings.Kie.TimeoutSeconds = 1;
        _settings.Ollama.Url = _ollama.Url;
        _settings.Ollama.TimeoutSeconds = 1;
    }

    private Task<AnswerResult> AskAsync(
        string question = Question, FaqEntry? clicked = null, bool lithuanian = false, string? key = "test-key")
    {
        return new AnswerService(_faq, _settings, key).AskAsync(question, clicked, lithuanian);
    }

    [Fact]
    public async Task KieAnswersFirst()
    {
        AnswerResult result = await AskAsync();

        Assert.Equal(new AnswerResult(AnswerSource.Kie, GoodAnswer), result);
        Assert.Equal("Bearer test-key", _kie.LastKey);
        Assert.Empty(_ollama.Requests);
    }

    [Fact]
    public async Task KieGetsTheQuestionAndEveryCard()
    {
        await AskAsync();

        using JsonDocument request = JsonDocument.Parse(_kie.Requests.Single());
        Assert.Equal("claude-haiku-5-5", request.RootElement.GetProperty("model").GetString());
        Assert.False(request.RootElement.GetProperty("stream").GetBoolean());
        Assert.Contains(Question, _kie.LastPrompt());
        Assert.All(_faq.Entries, card => Assert.Contains("\"id\":" + card.Id + ",", _kie.LastPrompt()));
    }

    [Fact]
    public async Task WhenNoCardFitsTheAppDoesNotGuess()
    {
        _kie.Reply = TestData.KieReply(0, "");

        Assert.Equal(new AnswerResult(AnswerSource.NotSure, null), await AskAsync());
        Assert.Empty(_ollama.Requests);
    }

    // The real Kie.ai sends errors with status 200, so the text decides
    [Theory]
    [InlineData(200, "{\"code\":401,\"msg\":\"Unauthorized\"}")]
    [InlineData(200, "{\"code\":402,\"msg\":\"Insufficient credits\"}")]
    [InlineData(429, "{\"error\":{\"type\":\"rate_limit\"}}")]
    [InlineData(200, "<html>oops")]
    [InlineData(200, "")]
    [InlineData(200, "{\"content\":[{\"type\":\"text\",\"text\":\"hello\"}]}")]
    public async Task WhenKieFailsOllamaAnswers(int status, string reply)
    {
        _kie.Status = status;
        _kie.Reply = reply;

        Assert.Equal(new AnswerResult(AnswerSource.Ollama, OllamaAnswer), await AskAsync());
    }

    [Fact]
    public async Task UnknownCardOrWrongTypeCountsAsFailed()
    {
        foreach (object cardId in new object[] { 999, "35" })
        {
            _kie.Reply = TestData.KieReply(cardId, "hi");
            Assert.Equal(AnswerSource.Ollama, (await AskAsync()).Source);
        }
    }

    [Fact]
    public async Task WhenKieIsTooSlowOllamaAnswers()
    {
        _kie.Delay = TimeSpan.FromSeconds(3);
        Assert.Equal(AnswerSource.Ollama, (await AskAsync()).Source);
    }

    [Fact]
    public async Task WhenBothFailTheStudentGetsThePlainAnswer()
    {
        _settings.Kie.Url = FakeServer.DeadUrl();
        _settings.Ollama.Url = FakeServer.DeadUrl();

        Assert.Equal(new AnswerResult(AnswerSource.PlainFaq, _library.AnswerEn), await AskAsync());
    }

    [Fact]
    public async Task UnsafeAnswersAreNeverShown()
    {
        // "zzz" matches no keyword, so this also proves that the card chosen by Kie.ai is kept
        _kie.Reply = TestData.KieReply(_library.Id, "Open on Saturday until 23:00.");
        _ollama.Reply = TestData.OllamaReply("Come on Sunday!");

        Assert.Equal(new AnswerResult(AnswerSource.PlainFaq, _library.AnswerEn), await AskAsync("zzz"));
    }

    [Fact]
    public async Task WithoutAKeyNothingIsSentToKie()
    {
        Assert.Equal(AnswerSource.Ollama, (await AskAsync(key: null)).Source);
        Assert.Empty(_kie.Requests);
    }

    [Theory]
    [InlineData(AiMode.Off, AnswerSource.PlainFaq, 0, 0)]
    [InlineData(AiMode.Ollama, AnswerSource.Ollama, 0, 1)]     // nothing leaves the computer
    [InlineData(AiMode.Kie, AnswerSource.PlainFaq, 1, 0)]      // Kie.ai fails here, Ollama is not asked
    public async Task TheModeDecidesWhoIsAsked(AiMode mode, AnswerSource expected, int kieCalls, int ollamaCalls)
    {
        _settings.AiMode = mode;
        _kie.Reply = "error";

        Assert.Equal(expected, (await AskAsync()).Source);
        Assert.Equal(kieCalls, _kie.Requests.Count);
        Assert.Equal(ollamaCalls, _ollama.Requests.Count);
    }

    [Fact]
    public async Task InLithuanianOllamaIsSkipped()
    {
        _kie.Reply = "error";

        Assert.Equal(new AnswerResult(AnswerSource.PlainFaq, _library.AnswerLt), await AskAsync(lithuanian: true));
        Assert.Empty(_ollama.Requests);
    }

    [Fact]
    public async Task AClickedQuestionSendsOnlyItsCardAndIsAlwaysAnswered()
    {
        _kie.Reply = TestData.KieReply(0, "");
        _ollama.Reply = "error";

        AnswerResult result = await AskAsync(_library.QuestionEn, clicked: _library);

        Assert.Equal(new AnswerResult(AnswerSource.PlainFaq, _library.AnswerEn), result);
        Assert.DoesNotContain("tuition", _kie.LastPrompt());
    }

    public void Dispose()
    {
        _kie.Dispose();
        _ollama.Dispose();
    }
}
