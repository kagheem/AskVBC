namespace AskVBC;

public partial class Form1 : Form
{
    private readonly FaqService _service = new FaqService();
    private readonly OllamaService _ollama = new OllamaService();
    private bool _useAi = true;                  // AI mode on or off
    private bool _useAiInLithuanian = true;      // tested 2026-12-15: understandable, small grammar mistakes
    private string _language = "EN";             // "EN" or "LT"
    private bool _reflowing;

    // Fade-in animation for new bubbles (bubble -> progress from 0 to 1)
    private readonly Dictionary<BubbleLabel, float> _fading = new Dictionary<BubbleLabel, float>();
    private readonly System.Windows.Forms.Timer _fadeTimer = new System.Windows.Forms.Timer { Interval = 15 };

    // "Typing..." indicator
    private readonly System.Windows.Forms.Timer _typingTimer = new System.Windows.Forms.Timer { Interval = 30 };
    private Panel? _typingRow;
    private BubbleLabel? _typingBubble;
    private int _typingTicks;
    private DateTime _typingStarted;

    // Login: who is using the app (null in developer mode, without Supabase)
    private readonly SupabaseAuth? _auth;
    private readonly UserSession? _session;

    // True when the student clicked "Log out" (Program.cs then shows the login window)
    public bool LoggedOut { get; private set; }
    public string Language => _language;

    private readonly Label lblUser = new Label();
    private readonly RoundButton btnLogout = new RoundButton();

    // "My chats": saving conversations (null in developer mode)
    private readonly ChatStore? _store;
    private string? _currentChatId;          // null = this chat is not saved yet
    private int _chatNumber;                 // changes on "New chat", so a late save can't mix two chats
    private bool _saveWarningShown;
    private readonly SemaphoreSlim _saveLock = new SemaphoreSlim(1, 1);   // one save at a time
    private readonly RoundButton btnMyChats = new RoundButton();
    private readonly RoundButton btnNewChat = new RoundButton();

    // Developer mode: no login
    public Form1() : this(null, null, "EN")
    {
    }

    public Form1(SupabaseAuth? auth, UserSession? session, string language)
    {
        InitializeComponent();

        _auth = auth;
        _session = session;
        _language = language == "LT" ? "LT" : "EN";
        if (auth != null && session != null)
        {
            _store = new ChatStore(auth, session);
        }
        SetUpAccountArea();
        SetUpChatButtons();

        // Load the cards from faq.json
        _service.Load();

        // When the window changes size, rearrange the bubbles
        flowChat.ClientSizeChanged += (s, e) => ReflowRows();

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
        ShowGreeting();
    }

    private void ShowGreeting()
    {
        AddMessage("Ask VBC", T(
            "Hello! I can answer questions about VBC. Type your question below or pick a topic on the left.",
            "Sveiki! Galiu atsakyti į klausimus apie VBC. Parašykite klausimą žemiau arba pasirinkite temą kairėje."));
    }

    // "My chats" in the sidebar (under the topics) and "New chat" in the header
    private void SetUpChatButtons()
    {
        if (_store == null)
        {
            return; // developer mode: nothing is saved
        }

        btnMyChats.BackColor = Color.FromArgb(36, 36, 36);
        btnMyChats.HoverColor = Color.FromArgb(62, 62, 62);
        btnMyChats.ForeColor = Color.White;
        btnMyChats.Radius = btnCampus.Radius;
        btnMyChats.LeftAligned = btnCampus.LeftAligned;
        btnMyChats.Font = btnCampus.Font;
        btnMyChats.Location = new Point(btnCampus.Left, btnCampus.Bottom + 16);
        btnMyChats.Size = btnCampus.Size;
        btnMyChats.Click += async (s, e) => await OpenMyChatsAsync();
        pnlSidebar.Controls.Add(btnMyChats);

        btnNewChat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNewChat.BackColor = Color.White;
        btnNewChat.HoverColor = Color.FromArgb(255, 232, 222);
        btnNewChat.ForeColor = Color.FromArgb(30, 30, 30);
        btnNewChat.Radius = 18;
        btnNewChat.Font = new Font("Bahnschrift", 10F, FontStyle.Bold, GraphicsUnit.Point);
        btnNewChat.Size = new Size(130, 36);
        btnNewChat.Location = new Point(pnlHeader.ClientSize.Width - btnNewChat.Width - 24,
            (pnlHeader.ClientSize.Height - btnNewChat.Height) / 2);
        btnNewChat.Click += (s, e) => StartNewChat();
        pnlHeader.Controls.Add(btnNewChat);
    }

    // Empties the chat area (used by "New chat" and when opening an old chat)
    private void ClearChat()
    {
        var old = flowChat.Controls.Cast<Control>().ToList();
        flowChat.Controls.Clear();
        _fading.Clear();
        foreach (Control c in old)
        {
            c.Dispose();
        }
    }

    private void StartNewChat()
    {
        if (_typingRow != null)
        {
            return; // wait until the current answer has appeared
        }

        ClearChat();
        _currentChatId = null;
        _chatNumber++;
        _saveWarningShown = false;
        ShowGreeting();
        txtInput.Focus();
    }

    // Saves one question and its answer. The first question creates the chat and becomes its title.
    private async Task SaveExchangeAsync(string question, string answer, string? source)
    {
        if (_store == null)
        {
            return;
        }

        int chatNumber = _chatNumber;
        await _saveLock.WaitAsync();
        try
        {
            string? chatId = _currentChatId;
            if (chatId == null)
            {
                string title = question.Length > 60 ? question.Substring(0, 57) + "..." : question;
                chatId = await _store.CreateChatAsync(title);
                if (chatId == null)
                {
                    ShowSaveWarning();
                    return;
                }

                // Only remember it if the student did not start a new chat meanwhile
                if (chatNumber == _chatNumber)
                {
                    _currentChatId = chatId;
                }
            }

            bool ok = await _store.AddMessageAsync(chatId, "user", question, null)
                      && await _store.AddMessageAsync(chatId, "assistant", answer, source);
            if (!ok)
            {
                ShowSaveWarning();
            }
        }
        catch (Exception)
        {
            ShowSaveWarning();
        }
        finally
        {
            _saveLock.Release();
        }
    }

    // Tells the student once per chat that saving failed (the chat itself still works)
    private void ShowSaveWarning()
    {
        if (_saveWarningShown || IsDisposed)
        {
            return;
        }

        _saveWarningShown = true;
        AddNote(T(
            "This chat could not be saved to My chats. Check your internet connection.",
            "Šio pokalbio nepavyko išsaugoti. Patikrinkite interneto ryšį."));
    }

    // Opens the "My chats" window; if the student picks a chat, shows it here
    private async Task OpenMyChatsAsync()
    {
        if (_store == null || _typingRow != null)
        {
            return;
        }

        string? pickedId;
        List<string> deleted;
        using (var dialog = new ChatsForm(_store, _language))
        {
            dialog.ShowDialog(this);
            pickedId = dialog.SelectedChatId;
            deleted = dialog.DeletedChatIds;
        }

        // The chat on screen was deleted: start fresh
        if (_currentChatId != null && deleted.Contains(_currentChatId) && pickedId == null)
        {
            StartNewChat();
        }

        if (pickedId != null)
        {
            await LoadChatAsync(pickedId);
        }
    }

    private async Task LoadChatAsync(string chatId)
    {
        List<ChatMessage>? messages = await _store!.LoadMessagesAsync(chatId);
        if (messages == null)
        {
            AddNote(T("Could not open this chat. Check your internet connection.",
                      "Nepavyko atidaryti pokalbio. Patikrinkite interneto ryšį."));
            return;
        }

        ClearChat();
        _currentChatId = chatId;
        _chatNumber++;
        _saveWarningShown = false;

        flowChat.SuspendLayout();
        foreach (ChatMessage m in messages)
        {
            AddMessage(m.Role == "user" ? "You" : "Ask VBC", m.Content, false);
            if (m.Role == "assistant" && !string.IsNullOrWhiteSpace(m.Source))
            {
                AddNote(m.Source);
            }
        }
        flowChat.ResumeLayout();

        AddNote(T("You can continue this chat below.", "Šį pokalbį galite tęsti žemiau."));
    }

    // Adds the student's email and a "Log out" button to the sidebar, above LANGUAGE
    private void SetUpAccountArea()
    {
        if (_session == null)
        {
            return; // developer mode: nobody is logged in
        }

        lblUser.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblUser.AutoSize = false;
        lblUser.AutoEllipsis = true;   // a long email ends with "..."
        lblUser.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        lblUser.ForeColor = Color.FromArgb(170, 170, 170);
        lblUser.Location = new Point(26, lblLanguage.Top - 82);
        lblUser.Size = new Size(184, 20);
        lblUser.Text = _session.Email;

        btnLogout.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnLogout.BackColor = Color.FromArgb(36, 36, 36);
        btnLogout.HoverColor = Color.FromArgb(62, 62, 62);
        btnLogout.ForeColor = Color.White;
        btnLogout.Radius = 19;
        btnLogout.Font = new Font("Bahnschrift", 10F, FontStyle.Bold, GraphicsUnit.Point);
        btnLogout.Location = new Point(22, lblLanguage.Top - 58);
        btnLogout.Size = new Size(186, 38);
        btnLogout.Click += async (s, e) => await LogOutAsync();

        pnlSidebar.Controls.Add(lblUser);
        pnlSidebar.Controls.Add(btnLogout);
    }

    private async Task LogOutAsync()
    {
        btnLogout.Enabled = false;
        if (_auth != null && _session != null)
        {
            await _auth.LogOutAsync(_session);
        }

        LoggedOut = true;
        Close();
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
        btnLogout.Text = T("Log out", "Atsijungti");
        btnMyChats.Text = T("My chats", "Mano pokalbiai");
        btnNewChat.Text = T("+ New chat", "+ Naujas");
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

        AddMessage("Ask VBC", T(
            "Here are some questions about \"" + topicName + "\":",
            "Keli klausimai tema \"" + topicName + "\":"));
        AddSuggestions(entries);
    }

    // Adds a row of clickable question chips to the chat
    private void AddSuggestions(List<FaqEntry> entries)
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

        bool lt = _language == "LT";
        string languageName = lt ? "Lithuanian" : "English";
        bool aiAllowed = _useAi && (!lt || _useAiInLithuanian);

        // Used when there is no FAQ card and the AI is off or not running
        string reply = T(
            "I'm not sure about this one, so I won't guess. Please contact the Study Department: [email to be added]",
            "Dėl šio klausimo neturiu patikimo atsakymo, todėl nespėlioju. Susisiekite su Studijų skyriumi: [el. paštas bus pridėtas]");
        string? sourceNote = null;   // the grey line under the answer

        FaqEntry? entry = null;
        try
        {
            // Use the clicked card, or ask the librarian to search
            entry = known ?? _service.FindAnswer(text);
            if (entry != null)
            {
                // 1) The FAQ has an answer: use the official text
                string faqAnswer = (lt && !string.IsNullOrWhiteSpace(entry.AnswerLt))
                    ? entry.AnswerLt
                    : entry.AnswerEn;
                reply = faqAnswer;

                string source = (lt && !string.IsNullOrWhiteSpace(entry.SourceLt)) ? entry.SourceLt : entry.SourceEn;
                if (!string.IsNullOrWhiteSpace(source))
                {
                    sourceNote = T("Source: ", "Šaltinis: ") + source;
                }

                // Optional: ask Ollama to make the answer friendlier (checked by the safety net)
                if (aiAllowed)
                {
                    string? aiReply = await _ollama.RewriteAsync(faqAnswer, text, languageName);
                    if (aiReply != null)
                    {
                        reply = aiReply;
                    }
                }
            }
            else if (aiAllowed)
            {
                // 2) No FAQ card: let the AI answer from general knowledge, with a clear warning label
                string? aiReply = await _ollama.AnswerFreelyAsync(text, languageName);
                if (aiReply != null)
                {
                    reply = aiReply;
                    sourceNote = T(
                        "AI answer, not from official VBC sources. Please double-check important information.",
                        "DI atsakymas, ne iš oficialių VBC šaltinių. Svarbią informaciją pasitikrinkite.");
                }
            }
        }
        finally
        {
            await FinishTypingAsync(reply);
        }

        if (sourceNote != null)
        {
            AddNote(sourceNote);
        }

        if (entry != null)
        {
            ShowFollowUps(entry);
        }

        // Save the question and the answer to "My chats" (only when logged in)
        await SaveExchangeAsync(text, reply, sourceNote);
    }

    // Under an answer: related questions to click
    private void ShowFollowUps(FaqEntry entry)
    {
        // Turn the follow-up Id numbers into cards (skip any Id that does not exist)
        List<FaqEntry> followUps = entry.FollowUps
            .Select(id => _service.FindById(id))
            .Where(f => f != null)
            .Select(f => f!)
            .ToList();

        if (followUps.Count > 0)
        {
            AddNote(T("You may also ask:", "Taip pat galite paklausti:"));
            AddSuggestions(followUps);
        }
    }

    // Adds a small grey line of text to the chat (used for sources and hints)
    private void AddNote(string text)
    {
        var note = new Label
        {
            Text = text,
            Font = new Font("Segoe UI", 9F, FontStyle.Italic, GraphicsUnit.Point),
            ForeColor = Color.FromArgb(120, 120, 120),
            BackColor = flowChat.BackColor,
            AutoSize = false,
            UseMnemonic = false,
            Padding = new Padding(6, 0, 0, 0)
        };

        var row = new Panel
        {
            BackColor = flowChat.BackColor,
            Margin = new Padding(0, 0, 0, 6),
            Tag = "note"
        };
        row.Controls.Add(note);
        flowChat.Controls.Add(row);

        LayoutRow(row);
        flowChat.ScrollControlIntoView(row);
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

        if (row.Tag is string noteKind && noteKind == "note")
        {
            LayoutNote(row);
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

    // Sizes a note row: the grey text wraps if it is too long
    private void LayoutNote(Panel row)
    {
        int rowWidth = flowChat.ClientSize.Width - flowChat.Padding.Horizontal - row.Margin.Horizontal;
        if (rowWidth < 100)
        {
            return;
        }

        var note = (Label)row.Controls[0];
        int maxWidth = (int)(rowWidth * 0.72);
        Size size = TextRenderer.MeasureText(note.Text, note.Font,
            new Size(maxWidth - note.Padding.Horizontal, 0), TextFormatFlags.WordBreak);
        note.SetBounds(0, 0, size.Width + note.Padding.Horizontal + 2, size.Height);
        row.Size = new Size(rowWidth, note.Height);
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