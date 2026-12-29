namespace AskVBC.Tests;

// The last few questions are sent along, so "and for IT?" can be understood
public sealed class MemoryTests : IDisposable
{
    private readonly FaqService _faq = TestData.LoadFaq();
    private readonly FakeServer _kie = new FakeServer { Reply = TestData.KieReply(0, "") };
    private readonly AppSettings _settings = new AppSettings { AiMode = AiMode.Kie, RememberQuestions = 3 };

    public MemoryTests()
    {
        _settings.Kie.Url = _kie.Url;
    }

    // Asks all questions in one chat and returns what Kie.ai got with the last one
    private async Task<string> LastPromptAfterAsync(params string[] questions)
    {
        var answers = new AnswerService(_faq, _settings, "test-key");
        foreach (string question in questions)
        {
            await answers.AskAsync(question, null, false);
        }
        return _kie.LastPrompt();
    }

    [Fact]
    public async Task TheFirstQuestionHasNoMemory()
    {
        Assert.DoesNotContain("Earlier in this chat", await LastPromptAfterAsync("Q-1"));
    }

    [Fact]
    public async Task OnlyTheLastThreeQuestionsAreRemembered()
    {
        string prompt = await LastPromptAfterAsync("Q-1", "Q-2", "Q-3", "Q-4", "Q-5");

        Assert.DoesNotContain("Q-1", prompt);
        Assert.Contains("Q-2", prompt);
        Assert.True(prompt.IndexOf("Q-2") < prompt.IndexOf("Q-4"), "The oldest question must come first");
    }

    [Fact]
    public async Task TheAnswerIsRememberedToo()
    {
        FaqEntry wifi = TestData.Card(_faq, "Wi-Fi");
        _kie.Reply = TestData.KieReply(wifi.Id, "The network is called VVK_Stud, my friend.");

        Assert.Contains("my friend", await LastPromptAfterAsync("wifi?", "and the password?"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ZeroTurnsMemoryOff(int remember)
    {
        _settings.RememberQuestions = remember;
        Assert.DoesNotContain("Q-1", await LastPromptAfterAsync("Q-1", "Q-2"));
    }

    [Fact]
    public async Task AClickedQuestionSendsNoMemoryButIsRemembered()
    {
        var answers = new AnswerService(_faq, _settings, "test-key");
        await answers.AskAsync("Q-1", null, false);

        await answers.AskAsync("Q-clicked", _faq.Entries[0], false);
        Assert.DoesNotContain("Q-1", _kie.LastPrompt());

        await answers.AskAsync("Q-3", null, false);
        Assert.Contains("Q-clicked", _kie.LastPrompt());
    }

    public void Dispose()
    {
        _kie.Dispose();
    }
}
