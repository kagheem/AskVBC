namespace AskVBC.Tests;

// The check that stops an AI answer with facts that are not in the card
public class AnswerSafetyTests
{
    private const string Card = "The library is open on Monday, 10:00-16:00.";

    [Theory]
    [InlineData("You can visit the library on Monday, 10:00-16:00.")]
    [InlineData("It is open on Monday!")]
    public void SameFactsInOtherWordsAreSafe(string answer)
    {
        Assert.True(AnswerSafety.LooksSafe(answer, Card, "library?"));
    }

    [Theory]
    [InlineData("It is open on Monday until 18:00.")]                // new number
    [InlineData("It is open on Monday and Saturday.")]               // new day
    [InlineData("Biblioteka dirba šeštadienį.")]                     // new day in Lithuanian
    [InlineData("It opens in September.")]                           // new month
    [InlineData("According to the FAQ, it is open on Monday.")]      // talks about its instructions
    [InlineData("As an AI, I think it is open on Monday.")]
    public void NewFactsAreRejected(string answer)
    {
        Assert.False(AnswerSafety.LooksSafe(answer, Card, "library?"));
    }

    [Fact]
    public void MuchLongerAnswersAreRejected()
    {
        string answer = Card + " " + string.Concat(Enumerable.Repeat("You will love it there. ", 10));
        Assert.False(AnswerSafety.LooksSafe(answer, Card, "library?"));
    }
}
