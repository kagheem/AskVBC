namespace AskVBC;

// The "My chats" window: a list of the student's saved conversations.
// Double-click (or "Open") shows one in the main window; "Delete" removes it forever.
public class ChatsForm : Form
{
    private static readonly Color Orange = Color.FromArgb(242, 107, 56);
    private static readonly Color OrangeHover = Color.FromArgb(214, 88, 40);
    private static readonly Color Dark = Color.FromArgb(36, 36, 36);
    private static readonly Color DarkHover = Color.FromArgb(62, 62, 62);

    private readonly ChatStore _store;
    private readonly string _language;
    private List<ChatSummary> _chats = new List<ChatSummary>();

    private readonly Label _lblTitle = new Label();
    private readonly Label _lblStatus = new Label();
    private readonly ListBox _list = new ListBox();
    private readonly RoundButton _btnOpen = new RoundButton();
    private readonly RoundButton _btnDelete = new RoundButton();

    // What the main window needs to know afterwards
    public string? SelectedChatId { get; private set; }
    public List<string> DeletedChatIds { get; } = new List<string>();

    public ChatsForm(ChatStore store, string language)
    {
        _store = store;
        _language = language;

        Text = T("My chats", "Mano pokalbiai");
        ClientSize = new Size(460, 480);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(247, 244, 241);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        _lblTitle.Text = T("My chats", "Mano pokalbiai");
        _lblTitle.Font = new Font("Bahnschrift", 16F, FontStyle.Bold, GraphicsUnit.Point);
        _lblTitle.AutoSize = true;
        _lblTitle.Location = new Point(24, 20);

        _lblStatus.AutoSize = false;
        _lblStatus.ForeColor = Color.FromArgb(120, 120, 120);
        _lblStatus.Location = new Point(24, 58);
        _lblStatus.Size = new Size(412, 22);

        _list.Location = new Point(24, 86);
        _list.Size = new Size(412, 310);
        _list.BorderStyle = BorderStyle.FixedSingle;
        _list.IntegralHeight = false;
        _list.DoubleClick += (s, e) => OpenSelected();
        _list.SelectedIndexChanged += (s, e) => UpdateButtons();

        SetUpButton(_btnOpen, T("Open", "Atidaryti"), Orange, OrangeHover, 24);
        SetUpButton(_btnDelete, T("Delete", "Ištrinti"), Dark, DarkHover, 168);
        _btnOpen.Click += (s, e) => OpenSelected();
        _btnDelete.Click += async (s, e) => await DeleteSelectedAsync();

        Controls.AddRange(new Control[] { _lblTitle, _lblStatus, _list, _btnOpen, _btnDelete });
        AcceptButton = _btnOpen;

        // Load the list when the window appears
        Shown += async (s, e) => await LoadListAsync();
        UpdateButtons();
    }

    private string T(string english, string lithuanian)
    {
        return _language == "LT" ? lithuanian : english;
    }

    private static void SetUpButton(RoundButton button, string text, Color color, Color hover, int left)
    {
        button.Text = text;
        button.BackColor = color;
        button.HoverColor = hover;
        button.ForeColor = Color.White;
        button.Radius = 18;
        button.Font = new Font("Bahnschrift", 10F, FontStyle.Bold, GraphicsUnit.Point);
        button.Location = new Point(left, 414);
        button.Size = new Size(132, 40);
    }

    private void UpdateButtons()
    {
        bool picked = _list.SelectedIndex >= 0;
        _btnOpen.Enabled = picked;
        _btnDelete.Enabled = picked;
    }

    private async Task LoadListAsync()
    {
        _lblStatus.Text = T("Loading...", "Įkeliama...");
        UseWaitCursor = true;

        List<ChatSummary>? chats = null;
        try
        {
            chats = await _store.ListChatsAsync();
        }
        catch (Exception)
        {
            chats = null;
        }

        UseWaitCursor = false;
        if (IsDisposed)
        {
            return;
        }

        if (chats == null)
        {
            _lblStatus.Text = T("Could not load your chats. Check your internet connection.",
                                "Nepavyko įkelti pokalbių. Patikrinkite interneto ryšį.");
            return;
        }

        _chats = chats;
        _list.Items.Clear();
        foreach (ChatSummary chat in _chats)
        {
            // e.g. "15 Dec 14:05   How do I pay my tuition fee?"
            _list.Items.Add(chat.UpdatedAt.ToLocalTime().ToString("dd MMM HH:mm") + "   " + chat.Title);
        }

        _lblStatus.Text = _chats.Count == 0
            ? T("No saved chats yet. Ask a question and it will appear here.",
                "Išsaugotų pokalbių dar nėra. Užduokite klausimą ir jis atsiras čia.")
            : T("Double-click a chat to open it.", "Dukart spustelėkite pokalbį, kad jį atidarytumėte.");
        UpdateButtons();
    }

    private void OpenSelected()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _chats.Count)
        {
            return;
        }

        SelectedChatId = _chats[i].Id;
        DialogResult = DialogResult.OK;
    }

    private async Task DeleteSelectedAsync()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _chats.Count)
        {
            return;
        }

        ChatSummary chat = _chats[i];
        DialogResult answer = MessageBox.Show(this,
            T("Delete this chat forever?\n\n", "Ištrinti šį pokalbį visam laikui?\n\n") + chat.Title,
            T("Delete chat", "Ištrinti pokalbį"),
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        _btnDelete.Enabled = false;
        if (await _store.DeleteChatAsync(chat.Id))
        {
            DeletedChatIds.Add(chat.Id);
            _chats.RemoveAt(i);
            _list.Items.RemoveAt(i);
            _lblStatus.Text = T("Chat deleted.", "Pokalbis ištrintas.");
        }
        else
        {
            _lblStatus.Text = T("Could not delete the chat. Try again.", "Nepavyko ištrinti. Bandykite dar kartą.");
        }
        UpdateButtons();
    }
}
