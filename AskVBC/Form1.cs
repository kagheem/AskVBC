namespace AskVBC;

public partial class Form1 : Form
{
    private readonly FaqService _service = new FaqService();
    private readonly AnswerService _answers;     // Kie.ai, then Ollama, then the plain FAQ
    private string _language = "EN";             // "EN" or "LT"
    private bool _reflowing;

    // The topic list in the chat now: its title row and its row of questions
    private readonly List<Control> _topicRows = new List<Control>();
    private string _shownTopic = "";             // for example "Exams EN"

    // Fade-in animation for new bubbles (bubble -> progress from 0 to 1)
    private readonly Dictionary<BubbleLabel, float> _fading = new Dictionary<BubbleLabel, float>();
    private readonly System.Windows.Forms.Timer _fadeTimer = new System.Windows.Forms.Timer { Interval = 15 };

    // "Typing..." indicator
    private readonly System.Windows.Forms.Timer _typingTimer = new System.Windows.Forms.Timer { Interval = 30 };
    private Panel? _typingRow;
    private BubbleLabel? _typingBubble;
    private int _typingTicks;
    private DateTime _typingStarted;

    public Form1()
    {
        InitializeComponent();

        // The logo in the title bar and the taskbar (app.ico is built into the program)
        Icon = new Icon(typeof(Form1), "app.ico");

        // Load the cards from faq.json
        _service.Load();

        // Read appsettings.json and prepare the AI
        AppSettings settings = AppSettings.Load(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));
        _answers = new AnswerService(_service, settings, AppSettings.ReadKieApiKey());

        // When the window changes size, rearrange the bubbles
        flowChat.ClientSizeChanged += (s, e) => ReflowRows();

        // The chat panel decides on scrollbars while the rows still have their old width.
        // Ask it again after the rows fit, or a sideways scrollbar stays when the window shrinks.
        flowChat.Resize += (s, e) =>
        {
            ReflowRows();
            flowChat.PerformLayout();
        };

        _fadeTimer.Tick += FadeTick;
        _typingTimer.Tick += TypingTick;
        FormClosed += (s, e) =>
        {
            _fadeTimer.Stop();
            _typingTimer.Stop();
            _fadeTimer.Dispose();
            _typingTimer.Dispose();
        };

        // Language buttons
        btnEn.Click += (s, e) => SetLanguage("EN");
        btnLt.Click += (s, e) => SetLanguage("LT");

        // Quick-topic buttons (the first word is the Topic name used in faq.json)
        btnAdmissions.Click += (s, e) => ShowTopic("Admissions", btnAdmissions.Text);
        btnVisa.Click += (s, e) => ShowTopic("Visa", btnVisa.Text);
        btnExams.Click += (s, e) => ShowTopic("Exams", btnExams.Text);
        btnTimetable.Click += (s, e) => ShowTopic("Timetable", btnTimetable.Text);
        btnCampus.Click += (s, e) => ShowTopic("Campus", btnCampus.Text);

        ApplyLanguage();

        AddMessage("Ask VBC", T(
            "Hello! I can answer questions about VBC. Type your question below or pick a topic on the left.",
            "Sveiki! Galiu atsakyti į klausimus apie VBC. Parašykite klausimą žemiau arba pasirinkite temą kairėje."));
    }

    // Picks the English or the Lithuanian text
    private string T(string english, string lithuanian)
    {
        return _language == "LT" ? lithuanian : english;
    }

    // Switches the language and tells the student
    private void SetLanguage(string code)
    {
        if (_language == code)
        {
            return;
        }

        _language = code;
        ApplyLanguage();
        AddMessage("Ask VBC", T("Language changed to English.", "Kalba pakeista į lietuvių."));
    }

    // Updates every label and button to the current language
    private void ApplyLanguage()
    {
        bool lt = _language == "LT";
        Color orange = Color.FromArgb(242, 107, 56);
        Color dark = Color.FromArgb(36, 36, 36);

        // The active language button is orange
        btnEn.BackColor = lt ? dark : orange;
        btnEn.HoverColor = lt ? Color.FromArgb(62, 62, 62) : Color.FromArgb(214, 88, 40);
        btnLt.BackColor = lt ? orange : dark;
        btnLt.HoverColor = lt ? Color.FromArgb(214, 88, 40) : Color.FromArgb(62, 62, 62);
        btnEn.Invalidate();
        btnLt.Invalidate();

        Text = T("Ask VBC - Student Assistant", "Ask VBC - Studentų asistentas");
        lblSubtitle.Text = T("Student Assistant", "Studentų asistentas");
        lblTopics.Text = T("QUICK TOPICS", "GREITOS TEMOS");
        btnAdmissions.Text = T("Admissions", "Priėmimas");
        btnVisa.Text = T("Visa & permits", "Vizos ir leidimai");
        btnExams.Text = T("Exams", "Egzaminai");
        btnTimetable.Text = T("Timetable", "Tvarkaraštis");
        btnCampus.Text = T("Campus life", "Studentų gyvenimas");
        lblLanguage.Text = T("LANGUAGE", "KALBA");
        lblHeader.Text = T("Hi! How can I help you?", "Sveiki! Kuo galiu padėti?");
        lblHeaderSub.Text = T(
            "Admissions, visas, exams, timetable and campus life.",
            "Priėmimas, vizos, egzaminai, tvarkaraštis ir studentų gyvenimas.");
        txtInput.PlaceholderText = T("Type your question...", "Parašykite savo klausimą...");
        btnSend.Text = T("Send", "Siųsti");
    }

    // A student clicked a topic button: show that topic's questions as chips
    private void ShowTopic(string topic, string topicName)
    {
        if (_typingRow != null)
        {
            return;
        }

        List<FaqEntry> entries = _service.Entries
            .Where(en => string.Equals(en.Topic, topic, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (entries.Count == 0)
        {
            AddMessage("Ask VBC", T(
                "I don't have questions in this topic yet. You can still type your own question.",
                "Šioje temoje klausimų dar neturiu. Vis tiek galite parašyti savo klausimą."));
            return;
        }

        // Clicked again while its list is still the last thing in the chat: nothing to do
        string topicKey = topic + " " + _language;
        if (_shownTopic == topicKey && flowChat.Controls[flowChat.Controls.Count - 1] == _topicRows.LastOrDefault())
        {
            flowChat.ScrollControlIntoView(_topicRows[_topicRows.Count - 1]);
            return;
        }

        // Only one topic list at a time: hide the previous one
        HideTopic();
        _shownTopic = topicKey;
        _topicRows.Add(AddMessage("Ask VBC", T(
            "Here are some questions about \"" + topicName + "\":",
            "Keli klausimai tema \"" + topicName + "\":")));
        _topicRows.Add(AddSuggestions(entries));
    }

    // Removes the topic list from the chat
    private void HideTopic()
    {
        foreach (Control row in _topicRows)
        {
            flowChat.Controls.Remove(row);
            row.Dispose();
        }

        _topicRows.Clear();
        _shownTopic = "";
    }

    // Adds a row of clickable question chips to the chat and returns it
    private Panel AddSuggestions(List<FaqEntry> entries)
    {
        var row = new Panel
        {
            BackColor = flowChat.BackColor,
            Margin = new Padding(0, 0, 0, 8),
            Tag = "chips"
        };

        foreach (FaqEntry entry in entries)
        {
            string label = (_language == "LT" && !string.IsNullOrWhiteSpace(entry.QuestionLt))
                ? entry.QuestionLt
                : entry.QuestionEn;

            var chip = new RoundButton
            {
                Text = label,
                BackColor = Color.White,
                HoverColor = Color.FromArgb(255, 232, 222),
                ForeColor = Color.FromArgb(30, 30, 30),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point),
                Radius = 17,
                Height = 34
            };

            // Clicking a chip asks that exact question
            chip.Click += async (s, e) => await AskAsync(label, entry);
            row.Controls.Add(chip);
        }

        flowChat.Controls.Add(row);
        LayoutRow(row);
        flowChat.ScrollControlIntoView(row);
        return row;
    }

    // Runs when the student clicks Send (or presses Enter)
    private async void btnSend_Click(object? sender, EventArgs e)
    {
        string text = txtInput.Text.Trim();
        if (text == "" || _typingRow != null)
        {
            return;
        }

        txtInput.Clear();
        txtInput.Focus();
        await AskAsync(text, null);
    }

    // Shows the question, finds the answer, and shows it.
    // "known" is the card to use when the student clicked a chip.
    private async Task AskAsync(string text, FaqEntry? known)
    {
        // Wait until the previous answer has appeared
        if (_typingRow != null)
        {
            return;
        }

        AddMessage("You", text);
        StartTyping();

        string reply = T(
            "I'm not sure about this one, so I won't guess. Please contact the Studies Department: info@kolegija.lt",
            "Dėl šio klausimo neturiu patikimo atsakymo, todėl nespėlioju. Susisiekite su Studijų skyriumi: info@kolegija.lt");

        try
        {
            // Kie.ai first, then Ollama, then the plain FAQ answer
            AnswerResult result = await _answers.AskAsync(text, known, _language == "LT");
            if (result.Text != null)
            {
                reply = result.Text;
            }
        }
        finally
        {
            await FinishTypingAsync(reply);
        }
    }

    // Shows the pulsing dots while we search and wait for the AI
    private void StartTyping()
    {
        _typingTicks = 0;
        _typingStarted = DateTime.Now;
        _typingRow = AddMessage("Ask VBC", "\u25CF  \u25CF  \u25CF", false);
        _typingBubble = (BubbleLabel)_typingRow.Controls[0];
        _typingTimer.Start();
    }

    // Removes the dots and shows the real reply
    private async Task FinishTypingAsync(string reply)
    {
        // Keep the dots visible for at least ~0.9 seconds so it feels natural
        int remaining = 900 - (int)(DateTime.Now - _typingStarted).TotalMilliseconds;
        if (remaining > 0)
        {
            await Task.Delay(remaining);
        }

        _typingTimer.Stop();
        if (_typingRow != null)
        {
            flowChat.Controls.Remove(_typingRow);
            _typingRow.Dispose();
        }
        _typingRow = null;
        _typingBubble = null;

        AddMessage("Ask VBC", reply);
    }

    private void TypingTick(object? sender, EventArgs e)
    {
        _typingTicks++;

        // The dots pulse between faint and clear
        if (_typingBubble != null)
        {
            _typingBubble.Progress = 0.65f + 0.35f * (float)Math.Sin(_typingTicks * 0.25);
            _typingBubble.Invalidate();
        }
    }

    // Moves each new bubble from invisible to visible, sliding up a little
    private void FadeTick(object? sender, EventArgs e)
    {
        foreach (BubbleLabel bubble in _fading.Keys.ToList())
        {
            if (bubble.IsDisposed)
            {
                _fading.Remove(bubble);
                continue;
            }

            float t = Math.Min(1f, _fading[bubble] + 0.07f);
            _fading[bubble] = t;

            // "Ease out": fast at the start, slow at the end
            float eased = 1f - (float)Math.Pow(1f - t, 3);
            bubble.Progress = eased;
            bubble.Top = (int)((1f - eased) * 14);
            bubble.Invalidate();

            if (t >= 1f)
            {
                _fading.Remove(bubble);
            }
        }

        if (_fading.Count == 0)
        {
            _fadeTimer.Stop();
        }
    }

    // Adds one bubble to the chat and returns its row
    private Panel AddMessage(string who, string message, bool animate = true)
    {
        bool fromUser = who == "You";

        var bubble = new BubbleLabel
        {
            Text = message,
            Font = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Point),
            Padding = new Padding(16, 10, 16, 10),
            BubbleColor = fromUser ? Color.FromArgb(242, 107, 56) : Color.FromArgb(236, 231, 226),
            ForeColor = fromUser ? Color.White : Color.FromArgb(30, 30, 30),
            Tag = fromUser,
            Progress = animate ? 0f : 1f
        };

        // Each bubble sits in a "row" so we can push it left or right
        var row = new Panel
        {
            BackColor = flowChat.BackColor,
            Margin = new Padding(0, 0, 0, 8)
        };
        row.Controls.Add(bubble);
        flowChat.Controls.Add(row);

        LayoutRow(row);
        flowChat.ScrollControlIntoView(row);

        if (animate)
        {
            _fading[bubble] = 0f;
            _fadeTimer.Start();
        }

        return row;
    }

    // Sizes one row: a bubble goes left (app) or right (student); chips wrap over lines
    private void LayoutRow(Panel row)
    {
        if (row.Tag is string kind && kind == "chips")
        {
            LayoutChips(row);
            return;
        }

        var bubble = (BubbleLabel)row.Controls[0];
        bool fromUser = (bool)bubble.Tag!;

        int rowWidth = flowChat.ClientSize.Width - flowChat.Padding.Horizontal - row.Margin.Horizontal;
        if (rowWidth < 100)
        {
            return;
        }

        int maxBubbleWidth = (int)(rowWidth * 0.72);
        bubble.Size = bubble.GetPreferredSize(new Size(maxBubbleWidth, 0));
        bubble.Left = fromUser ? rowWidth - bubble.Width : 0;
        row.Size = new Size(rowWidth, bubble.Height);
    }

    // Places the chips side by side and starts a new line when there is no room
    private void LayoutChips(Panel row)
    {
        int rowWidth = flowChat.ClientSize.Width - flowChat.Padding.Horizontal - row.Margin.Horizontal;
        if (rowWidth < 100)
        {
            return;
        }

        int x = 0;
        int y = 0;
        foreach (RoundButton chip in row.Controls.OfType<RoundButton>())
        {
            int width = TextRenderer.MeasureText(chip.Text, chip.Font).Width + 40;
            width = Math.Min(width, rowWidth);

            if (x > 0 && x + width > rowWidth)
            {
                x = 0;
                y += 34 + 8;
            }

            chip.SetBounds(x, y, width, 34);
            x += width + 8;
        }

        row.Size = new Size(rowWidth, y + 34);
    }

    // Re-sizes every row (used when the window is resized)
    private void ReflowRows()
    {
        if (_reflowing)
        {
            return;
        }

        _reflowing = true;
        flowChat.SuspendLayout();
        foreach (Control c in flowChat.Controls)
        {
            if (c is Panel row)
            {
                LayoutRow(row);
            }
        }
        flowChat.ResumeLayout();
        _reflowing = false;
    }
}