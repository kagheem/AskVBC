namespace AskVBC;

// The first window: log in, or create an account.
// It works like a door with a guard: only students with a verified email get in.
public class LoginForm : Form
{
    private static readonly Color Orange = Color.FromArgb(242, 107, 56);
    private static readonly Color OrangeHover = Color.FromArgb(214, 88, 40);
    private static readonly Color Dark = Color.FromArgb(36, 36, 36);
    private static readonly Color DarkHover = Color.FromArgb(62, 62, 62);
    private static readonly Color Background = Color.FromArgb(247, 244, 241);
    private static readonly Color Grey = Color.FromArgb(120, 120, 120);
    private static readonly Color Red = Color.FromArgb(190, 40, 30);
    private static readonly Color Green = Color.FromArgb(30, 130, 70);

    private readonly SupabaseAuth _auth;
    private bool _signUpMode;         // false = "Log in", true = "Create account"

    // What the rest of the app needs after a successful login
    public UserSession? Session { get; private set; }
    public string Language { get; private set; }

    private readonly Label _lblTitle = new Label();
    private readonly Label _lblSubtitle = new Label();
    private readonly RoundButton _btnEn = new RoundButton();
    private readonly RoundButton _btnLt = new RoundButton();
    private readonly Label _lblEmail = new Label();
    private readonly TextBox _txtEmail = new TextBox();
    private readonly Label _lblPassword = new Label();
    private readonly TextBox _txtPassword = new TextBox();
    private readonly Label _lblPassword2 = new Label();
    private readonly TextBox _txtPassword2 = new TextBox();
    private readonly RoundButton _btnMain = new RoundButton();
    private readonly Label _lblStatus = new Label();
    private readonly LinkLabel _lnkResend = new LinkLabel();
    private readonly LinkLabel _lnkSwitch = new LinkLabel();

    public LoginForm(SupabaseAuth auth, string language)
    {
        _auth = auth;
        Language = language;

        Text = "Ask VBC";
        ClientSize = new Size(420, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Background;
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        _lblTitle.Text = "Ask VBC";
        _lblTitle.Font = new Font("Bahnschrift", 24F, FontStyle.Bold, GraphicsUnit.Point);
        _lblTitle.ForeColor = Dark;
        _lblTitle.AutoSize = true;
        _lblTitle.Location = new Point(36, 30);

        _lblSubtitle.ForeColor = Grey;
        _lblSubtitle.AutoSize = true;
        _lblSubtitle.Location = new Point(40, 78);

        SetUpLanguageButton(_btnEn, "EN", 292);
        SetUpLanguageButton(_btnLt, "LT", 342);
        _btnEn.Click += (s, e) => SetLanguage("EN");
        _btnLt.Click += (s, e) => SetLanguage("LT");

        SetUpField(_lblEmail, _txtEmail, 120);
        SetUpField(_lblPassword, _txtPassword, 186);
        SetUpField(_lblPassword2, _txtPassword2, 252);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword2.UseSystemPasswordChar = true;

        _btnMain.BackColor = Orange;
        _btnMain.HoverColor = OrangeHover;
        _btnMain.ForeColor = Color.White;
        _btnMain.Radius = 20;
        _btnMain.Font = new Font("Bahnschrift", 11F, FontStyle.Bold, GraphicsUnit.Point);
        _btnMain.Size = new Size(348, 44);
        _btnMain.Click += async (s, e) => await MainButtonClickAsync();

        _lblStatus.AutoSize = false;
        _lblStatus.Size = new Size(348, 60);

        _lnkResend.AutoSize = true;
        _lnkResend.Visible = false;
        _lnkResend.LinkColor = Orange;
        _lnkResend.LinkClicked += async (s, e) => await ResendClickAsync();

        _lnkSwitch.AutoSize = true;
        _lnkSwitch.LinkColor = Orange;
        _lnkSwitch.LinkClicked += (s, e) => SetMode(!_signUpMode);

        Controls.AddRange(new Control[]
        {
            _lblTitle, _lblSubtitle, _btnEn, _btnLt,
            _lblEmail, _txtEmail, _lblPassword, _txtPassword, _lblPassword2, _txtPassword2,
            _btnMain, _lblStatus, _lnkResend, _lnkSwitch
        });

        // Pressing Enter clicks the main button
        AcceptButton = _btnMain;

        SetMode(false);
        ApplyLanguage();
    }

    private string T(string english, string lithuanian)
    {
        return Language == "LT" ? lithuanian : english;
    }

    private static void SetUpLanguageButton(RoundButton button, string text, int left)
    {
        button.Text = text;
        button.ForeColor = Color.White;
        button.Radius = 16;
        button.Font = new Font("Bahnschrift", 9F, FontStyle.Bold, GraphicsUnit.Point);
        button.Location = new Point(left, 36);
        button.Size = new Size(44, 32);
        button.TabStop = false;
    }

    private static void SetUpField(Label label, TextBox box, int top)
    {
        label.AutoSize = true;
        label.ForeColor = Dark;
        label.Location = new Point(36, top);

        box.Location = new Point(36, top + 24);
        box.Size = new Size(348, 27);
    }

    // Switches between "Log in" and "Create account"
    private void SetMode(bool signUp)
    {
        _signUpMode = signUp;
        _lblPassword2.Visible = signUp;
        _txtPassword2.Visible = signUp;
        _txtPassword2.Clear();

        // Everything below the fields moves up when the 3rd field is hidden
        int top = signUp ? 326 : 260;
        _btnMain.Location = new Point(36, top);
        _lblStatus.Location = new Point(36, top + 56);
        _lnkResend.Location = new Point(36, top + 118);
        _lnkSwitch.Location = new Point(36, top + 150);

        ShowStatus("", Grey);
        _lnkResend.Visible = false;
        ApplyLanguage();
        _txtEmail.Focus();
    }

    private void SetLanguage(string code)
    {
        Language = code;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        bool lt = Language == "LT";
        _btnEn.BackColor = lt ? Dark : Orange;
        _btnEn.HoverColor = lt ? DarkHover : OrangeHover;
        _btnLt.BackColor = lt ? Orange : Dark;
        _btnLt.HoverColor = lt ? OrangeHover : DarkHover;
        _btnEn.Invalidate();
        _btnLt.Invalidate();

        _lblSubtitle.Text = _signUpMode
            ? T("Create your student account", "Sukurkite studento paskyrą")
            : T("Log in to your account", "Prisijunkite prie paskyros");
        _lblEmail.Text = T("Email", "El. paštas");
        _lblPassword.Text = T("Password", "Slaptažodis");
        _lblPassword2.Text = T("Repeat password", "Pakartokite slaptažodį");
        _btnMain.Text = _signUpMode ? T("Create account", "Sukurti paskyrą") : T("Log in", "Prisijungti");
        _lnkResend.Text = T("Send the verification email again", "Siųsti patvirtinimo laišką dar kartą");
        _lnkSwitch.Text = _signUpMode
            ? T("Already have an account? Log in", "Jau turite paskyrą? Prisijunkite")
            : T("New here? Create an account", "Pirmą kartą? Sukurkite paskyrą");
    }

    private void ShowStatus(string text, Color color)
    {
        _lblStatus.Text = text;
        _lblStatus.ForeColor = color;
    }

    // Grey out the buttons while we wait for Supabase, so nobody clicks twice
    private void SetBusy(bool busy)
    {
        _btnMain.Enabled = !busy;
        _lnkSwitch.Enabled = !busy;
        _lnkResend.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private async Task MainButtonClickAsync()
    {
        string email = _txtEmail.Text.Trim();
        string password = _txtPassword.Text;

        // Check simple mistakes here, before asking Supabase
        if (!email.Contains('@') || !email.Contains('.') || email.Contains(' '))
        {
            ShowStatus(T("Please enter a valid email address.", "Įveskite teisingą el. pašto adresą."), Red);
            return;
        }

        if (_signUpMode)
        {
            if (password.Length < 8)
            {
                ShowStatus(T("The password must have at least 8 characters.",
                             "Slaptažodyje turi būti bent 8 simboliai."), Red);
                return;
            }

            if (password != _txtPassword2.Text)
            {
                ShowStatus(T("The two passwords are not the same.", "Slaptažodžiai nesutampa."), Red);
                return;
            }
        }
        else if (password.Length == 0)
        {
            ShowStatus(T("Please enter your password.", "Įveskite slaptažodį."), Red);
            return;
        }

        SetBusy(true);
        ShowStatus(T("Please wait...", "Palaukite..."), Grey);

        try
        {
            if (_signUpMode)
            {
                AuthResult result = await _auth.SignUpAsync(email, password);
                if (result.Success)
                {
                    // Go back to "Log in", keep the email, and tell the student to check the inbox
                    SetMode(false);
                    _txtEmail.Text = email;
                    ShowStatus(T(
                        "Account created! We sent a link to " + email + ". Open it to verify your email, then log in here.",
                        "Paskyra sukurta! Išsiuntėme nuorodą adresu " + email + ". Atidarykite ją, kad patvirtintumėte el. paštą, tada prisijunkite čia."),
                        Green);
                    _lnkResend.Visible = true;
                    _txtPassword.Focus();
                }
                else
                {
                    ShowError(result.ErrorCode);
                }
            }
            else
            {
                AuthResult result = await _auth.LogInAsync(email, password);
                if (result.Success)
                {
                    Session = result.Session;
                    DialogResult = DialogResult.OK;   // closes this window and opens the chat
                    return;
                }

                ShowError(result.ErrorCode);
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                SetBusy(false);
            }
        }
    }

    private async Task ResendClickAsync()
    {
        string email = _txtEmail.Text.Trim();
        if (email.Length == 0)
        {
            ShowStatus(T("Please enter your email first.", "Pirmiausia įveskite el. paštą."), Red);
            return;
        }

        SetBusy(true);
        try
        {
            AuthResult result = await _auth.ResendVerificationAsync(email);
            if (result.Success)
            {
                ShowStatus(T("We sent the link again. Check your inbox and spam folder.",
                             "Nuorodą išsiuntėme dar kartą. Patikrinkite gautus ir šlamšto laiškus."), Green);
            }
            else
            {
                ShowError(result.ErrorCode);
            }
        }
        finally
        {
            SetBusy(false);
        }
    }

    // Turns Supabase's error code into a sentence the student understands
    private void ShowError(string code)
    {
        string message = code switch
        {
            "invalid_credentials" => T("Wrong email or password.", "Neteisingas el. paštas arba slaptažodis."),
            "email_not_confirmed" => T(
                "Your email is not verified yet. Open the link we sent you (check spam too).",
                "El. paštas dar nepatvirtintas. Atidarykite mūsų atsiųstą nuorodą (patikrinkite ir šlamštą)."),
            "user_already_exists" or "email_exists" => T(
                "An account with this email already exists. Please log in.",
                "Paskyra su šiuo el. paštu jau yra. Prisijunkite."),
            "weak_password" => T(
                "This password is too weak. Try a longer one.",
                "Slaptažodis per silpnas. Pabandykite ilgesnį."),
            "email_address_invalid" => T(
                "This email address is not accepted.", "Šis el. pašto adresas nepriimamas."),
            "over_email_send_rate_limit" or "over_request_rate_limit" => T(
                "Too many attempts. Please wait a while and try again.",
                "Per daug bandymų. Palaukite ir bandykite vėliau."),
            "signup_disabled" => T(
                "Creating new accounts is turned off right now.",
                "Naujų paskyrų kūrimas šiuo metu išjungtas."),
            "no_connection" => T(
                "Can't reach the server. Check your internet connection.",
                "Nepavyksta pasiekti serverio. Patikrinkite interneto ryšį."),
            _ => T("Something went wrong (" + code + "). Please try again.",
                   "Kažkas nepavyko (" + code + "). Bandykite dar kartą.")
        };

        ShowStatus(message, Red);
        _lnkResend.Visible = code == "email_not_confirmed";
    }
}
