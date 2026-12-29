namespace AskVBC.Tests;

// Finds mistakes in faq.json, for example after somebody edits a card
public class FaqCardTests
{
    private readonly FaqService _faq = TestData.LoadFaq();

    [Fact]
    public void EveryCardHasItsOwnId()
    {
        Assert.NotEmpty(_faq.Entries);
        Assert.Equal(_faq.Entries.Count, _faq.Entries.Select(card => card.Id).Distinct().Count());
        Assert.DoesNotContain(_faq.Entries, card => card.Id <= 0);   // 0 means "no card fits"
    }

    [Fact]
    public void EveryCardIsCompleteInBothLanguages()
    {
        string[] topics = { "Admissions", "Visa", "Exams", "Timetable", "Campus" };

        Assert.All(_faq.Entries, card =>
        {
            Assert.Contains(card.Topic, topics);
            Assert.NotEmpty(card.Keywords);
            foreach (string text in new[] { card.QuestionEn, card.QuestionLt, card.AnswerEn, card.AnswerLt })
            {
                Assert.False(string.IsNullOrWhiteSpace(text), "Empty text in card " + card.Id);
                Assert.DoesNotContain("to be added", text);
            }
        });
    }

    [Fact]
    public void EveryCardAnswerPassesTheSafetyCheck()
    {
        Assert.All(_faq.Entries, card =>
        {
            Assert.True(AnswerSafety.LooksSafe(card.AnswerEn, card.AnswerEn, ""));
            Assert.True(AnswerSafety.LooksSafe(card.AnswerLt, card.AnswerLt, ""));
        });
    }
}
