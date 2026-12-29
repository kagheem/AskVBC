namespace AskVBC.Tests;

// The backup search that is used when Kie.ai does not answer
public class KeywordSearchTests
{
    private readonly FaqService _faq = TestData.LoadFaq();

    [Fact]
    public void EveryCardIsFoundByItsOwnQuestion()
    {
        Assert.All(_faq.Entries, card =>
        {
            Assert.Equal(card.QuestionEn, _faq.FindAnswer(card.QuestionEn)?.QuestionEn);
            Assert.Equal(card.QuestionEn, _faq.FindAnswer(card.QuestionLt)?.QuestionEn);
        });
    }

    [Theory]
    [InlineData("when is my exam", "exam session start")]
    [InlineData("when are the retakes", "exam retakes")]
    [InlineData("i failed my exam", "fail an exam")]
    [InlineData("i am sick and have an exam", "I am ill")]
    [InlineData("how much does it cost to study here", "much is the tuition")]
    [InlineData("where do i pay the fee", "pay my tuition")]
    [InlineData("can i work with my visa", "work while")]
    [InlineData("is there a dorm", "live as a student")]
    [InlineData("library hours", "library open")]
    [InlineData("where is my schedule", "see my timetable")]
    [InlineData("i forgot my moodle password", "use Moodle")]
    [InlineData("i feel depressed", "emotional support")]
    [InlineData("kiek kainuoja studijos", "much is the tuition")]
    [InlineData("neišlaikiau egzamino", "fail an exam")]
    [InlineData("ar yra bendrabutis", "live as a student")]
    [InlineData("noriu dirbti", "work while")]
    public void EverydayWordingFindsTheRightCard(string question, string expected)
    {
        Assert.Contains(expected, _faq.FindAnswer(question)?.QuestionEn);
    }

    [Theory]
    [InlineData("libary hours", "library open")]            // a typo
    [InlineData("SCHOLARSHIP???", "scholarships")]          // capitals and punctuation
    [InlineData("tvarkarastis", "see my timetable")]        // no Lithuanian letters
    public void SmallMistakesAreAllowed(string question, string expected)
    {
        Assert.Contains(expected, _faq.FindAnswer(question)?.QuestionEn);
    }

    [Theory]
    [InlineData("purple banana")]
    [InlineData("???")]
    [InlineData("")]
    public void UnknownQuestionsFindNothing(string question)
    {
        Assert.Null(_faq.FindAnswer(question));
    }
}
