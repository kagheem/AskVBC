namespace AskVBC;

public class FaqEntry
{
    // A short unique number for this card, e.g. 1, 2, 3
    public int Id { get; set; }

    // The topic: "Admissions", "Visa", "Exams", "Timetable" or "Campus"
    public string Topic { get; set; } = "";

    // The question written in English and in Lithuanian
    public string QuestionEn { get; set; } = "";
    public string QuestionLt { get; set; } = "";

    // The answer written in English and in Lithuanian
    public string AnswerEn { get; set; } = "";
    public string AnswerLt { get; set; } = "";

    // The Lithuanian answer when we want it and have it, otherwise the English one
    public string AnswerIn(bool lithuanian)
    {
        return lithuanian && !string.IsNullOrWhiteSpace(AnswerLt) ? AnswerLt : AnswerEn;
    }

    // Words the app looks for in the student's question
    public List<string> Keywords { get; set; } = new List<string>();

    // Who to contact if the student needs a person
    public string Contact { get; set; } = "";
}