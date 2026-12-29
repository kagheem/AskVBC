using System.Reflection;

namespace AskVBC.Tests;

// Opens the real window outside the screen and clicks the topic buttons
public class TopicButtonTests
{
    [Fact]
    public void OnlyOneTopicListIsShown()
    {
        RunInWindow(form =>
        {
            Click(form, "btnExams");
            Assert.Contains("exam session", FirstQuestion(form));
            int rows = Chat(form).Controls.Count;

            Click(form, "btnExams");                         // the same topic again: nothing new
            Assert.Equal(rows, Chat(form).Controls.Count);

            Click(form, "btnVisa");                          // another topic: replaces the first
            Assert.Equal(rows, Chat(form).Controls.Count);
            Assert.Contains("residence permit", FirstQuestion(form));

            Click(form, "btnLt");                            // the list follows the language
            Click(form, "btnVisa");
            Assert.Contains("leidimą", FirstQuestion(form));
        });
    }

    private static T Field<T>(Form1 form, string name)
    {
        return (T)typeof(Form1).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(form)!;
    }

    private static FlowLayoutPanel Chat(Form1 form)
    {
        return Field<FlowLayoutPanel>(form, "flowChat");
    }

    private static string FirstQuestion(Form1 form)
    {
        Panel list = Assert.Single(Chat(form).Controls.OfType<Panel>(), row => row.Tag as string == "chips");
        return list.Controls[0].Text;
    }

    private static void Click(Form1 form, string button)
    {
        typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(Field<Control>(form, button), new object[] { EventArgs.Empty });
    }

    // Windows Forms needs its own kind of thread (STA)
    private static void RunInWindow(Action<Form1> test)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new Form1
                {
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-5000, -5000),
                    ShowInTaskbar = false
                };
                form.Show();
                test(form);
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
    }
}
