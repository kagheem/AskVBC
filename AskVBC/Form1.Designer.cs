#nullable disable
namespace AskVBC;

partial class Form1
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        pnlSidebar = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        lblTopics = new Label();
        btnAdmissions = new RoundButton();
        btnVisa = new RoundButton();
        btnExams = new RoundButton();
        btnTimetable = new RoundButton();
        btnCampus = new RoundButton();
        lblLanguage = new Label();
        btnEn = new RoundButton();
        btnLt = new RoundButton();
        pnlHeader = new Panel();
        lblHeader = new Label();
        lblHeaderSub = new Label();
        flowChat = new FlowLayoutPanel();
        pnlInput = new RoundPanel();
        txtInput = new TextBox();
        btnSend = new RoundButton();
        pnlSidebar.SuspendLayout();
        pnlHeader.SuspendLayout();
        pnlInput.SuspendLayout();
        SuspendLayout();

        // ---------- Sidebar (black, left) ----------
        pnlSidebar.BackColor = Color.FromArgb(20, 20, 20);
        pnlSidebar.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        pnlSidebar.Location = new Point(0, 0);
        pnlSidebar.Size = new Size(230, 640);
        pnlSidebar.Controls.Add(lblTitle);
        pnlSidebar.Controls.Add(lblSubtitle);
        pnlSidebar.Controls.Add(lblTopics);
        pnlSidebar.Controls.Add(btnAdmissions);
        pnlSidebar.Controls.Add(btnVisa);
        pnlSidebar.Controls.Add(btnExams);
        pnlSidebar.Controls.Add(btnTimetable);
        pnlSidebar.Controls.Add(btnCampus);
        pnlSidebar.Controls.Add(lblLanguage);
        pnlSidebar.Controls.Add(btnEn);
        pnlSidebar.Controls.Add(btnLt);

        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Bahnschrift", 22F, FontStyle.Bold, GraphicsUnit.Point);
        lblTitle.ForeColor = Color.FromArgb(242, 107, 56);
        lblTitle.Location = new Point(22, 22);
        lblTitle.Text = "Ask VBC";

        lblSubtitle.AutoSize = true;
        lblSubtitle.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        lblSubtitle.ForeColor = Color.FromArgb(170, 170, 170);
        lblSubtitle.Location = new Point(26, 66);
        lblSubtitle.Text = "Student Assistant";

        lblTopics.AutoSize = true;
        lblTopics.Font = new Font("Bahnschrift", 9F, FontStyle.Bold, GraphicsUnit.Point);
        lblTopics.ForeColor = Color.FromArgb(140, 140, 140);
        lblTopics.Location = new Point(26, 116);
        lblTopics.Text = "QUICK TOPICS";

        // ---------- Quick-topic buttons ----------
        btnAdmissions.BackColor = Color.FromArgb(36, 36, 36);
        btnAdmissions.HoverColor = Color.FromArgb(62, 62, 62);
        btnAdmissions.Radius = 14;
        btnAdmissions.LeftAligned = true;
        btnAdmissions.Font = new Font("Bahnschrift", 10F, FontStyle.Regular, GraphicsUnit.Point);
        btnAdmissions.ForeColor = Color.White;
        btnAdmissions.Location = new Point(22, 142);
        btnAdmissions.Size = new Size(186, 42);
        btnAdmissions.Text = "Admissions";

        btnVisa.BackColor = Color.FromArgb(36, 36, 36);
        btnVisa.HoverColor = Color.FromArgb(62, 62, 62);
        btnVisa.Radius = 14;
        btnVisa.LeftAligned = true;
        btnVisa.Font = new Font("Bahnschrift", 10F, FontStyle.Regular, GraphicsUnit.Point);
        btnVisa.ForeColor = Color.White;
        btnVisa.Location = new Point(22, 194);
        btnVisa.Size = new Size(186, 42);
        btnVisa.Text = "Visa & permits";

        btnExams.BackColor = Color.FromArgb(36, 36, 36);
        btnExams.HoverColor = Color.FromArgb(62, 62, 62);
        btnExams.Radius = 14;
        btnExams.LeftAligned = true;
        btnExams.Font = new Font("Bahnschrift", 10F, FontStyle.Regular, GraphicsUnit.Point);
        btnExams.ForeColor = Color.White;
        btnExams.Location = new Point(22, 246);
        btnExams.Size = new Size(186, 42);
        btnExams.Text = "Exams";

        btnTimetable.BackColor = Color.FromArgb(36, 36, 36);
        btnTimetable.HoverColor = Color.FromArgb(62, 62, 62);
        btnTimetable.Radius = 14;
        btnTimetable.LeftAligned = true;
        btnTimetable.Font = new Font("Bahnschrift", 10F, FontStyle.Regular, GraphicsUnit.Point);
        btnTimetable.ForeColor = Color.White;
        btnTimetable.Location = new Point(22, 298);
        btnTimetable.Size = new Size(186, 42);
        btnTimetable.Text = "Timetable";

        btnCampus.BackColor = Color.FromArgb(36, 36, 36);
        btnCampus.HoverColor = Color.FromArgb(62, 62, 62);
        btnCampus.Radius = 14;
        btnCampus.LeftAligned = true;
        btnCampus.Font = new Font("Bahnschrift", 10F, FontStyle.Regular, GraphicsUnit.Point);
        btnCampus.ForeColor = Color.White;
        btnCampus.Location = new Point(22, 350);
        btnCampus.Size = new Size(186, 42);
        btnCampus.Text = "Campus life";

        // ---------- Language buttons ----------
        lblLanguage.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblLanguage.AutoSize = true;
        lblLanguage.Font = new Font("Bahnschrift", 9F, FontStyle.Bold, GraphicsUnit.Point);
        lblLanguage.ForeColor = Color.FromArgb(140, 140, 140);
        lblLanguage.Location = new Point(26, 548);
        lblLanguage.Text = "LANGUAGE";

        btnEn.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnEn.BackColor = Color.FromArgb(242, 107, 56);
        btnEn.HoverColor = Color.FromArgb(214, 88, 40);
        btnEn.Radius = 19;
        btnEn.Font = new Font("Bahnschrift", 10F, FontStyle.Bold, GraphicsUnit.Point);
        btnEn.ForeColor = Color.White;
        btnEn.Location = new Point(22, 574);
        btnEn.Size = new Size(88, 38);
        btnEn.Text = "EN";

        btnLt.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnLt.BackColor = Color.FromArgb(36, 36, 36);
        btnLt.HoverColor = Color.FromArgb(62, 62, 62);
        btnLt.Radius = 19;
        btnLt.Font = new Font("Bahnschrift", 10F, FontStyle.Bold, GraphicsUnit.Point);
        btnLt.ForeColor = Color.White;
        btnLt.Location = new Point(120, 574);
        btnLt.Size = new Size(88, 38);
        btnLt.Text = "LT";

        // ---------- Orange header bar ----------
        pnlHeader.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlHeader.BackColor = Color.FromArgb(242, 107, 56);
        pnlHeader.Location = new Point(230, 0);
        pnlHeader.Size = new Size(730, 72);
        pnlHeader.Controls.Add(lblHeader);
        pnlHeader.Controls.Add(lblHeaderSub);

        lblHeader.AutoSize = true;
        lblHeader.Font = new Font("Bahnschrift", 16F, FontStyle.Bold, GraphicsUnit.Point);
        lblHeader.ForeColor = Color.White;
        lblHeader.Location = new Point(26, 10);
        lblHeader.Text = "Hi! How can I help you?";

        lblHeaderSub.AutoSize = true;
        lblHeaderSub.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        lblHeaderSub.ForeColor = Color.FromArgb(255, 235, 225);
        lblHeaderSub.Location = new Point(28, 42);
        lblHeaderSub.Text = "Admissions, visas, exams, timetable and campus life.";

        // ---------- Chat area (bubbles go here) ----------
        flowChat.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        flowChat.AutoScroll = true;
        flowChat.BackColor = Color.FromArgb(250, 247, 244);
        flowChat.FlowDirection = FlowDirection.TopDown;
        flowChat.Location = new Point(230, 72);
        flowChat.Padding = new Padding(16, 16, 16, 8);
        flowChat.Size = new Size(730, 488);
        flowChat.WrapContents = false;

        // ---------- Input bar ----------
        pnlInput.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        pnlInput.BackColor = Color.White;
        pnlInput.FillColor = Color.White;
        pnlInput.BorderColor = Color.FromArgb(226, 220, 214);
        pnlInput.Radius = 28;
        pnlInput.Location = new Point(254, 572);
        pnlInput.Size = new Size(682, 56);
        pnlInput.Controls.Add(txtInput);
        pnlInput.Controls.Add(btnSend);

        txtInput.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtInput.BackColor = Color.White;
        txtInput.BorderStyle = BorderStyle.None;
        txtInput.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point);
        txtInput.Location = new Point(24, 16);
        txtInput.Name = "txtInput";
        txtInput.PlaceholderText = "Type your question...";
        txtInput.Size = new Size(536, 22);

        btnSend.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSend.BackColor = Color.FromArgb(242, 107, 56);
        btnSend.HoverColor = Color.FromArgb(214, 88, 40);
        btnSend.Radius = 18;
        btnSend.Font = new Font("Bahnschrift", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
        btnSend.ForeColor = Color.White;
        btnSend.Location = new Point(578, 10);
        btnSend.Name = "btnSend";
        btnSend.Size = new Size(92, 36);
        btnSend.Text = "Send";
        btnSend.Click += btnSend_Click;

        // ---------- The window itself ----------
        AcceptButton = btnSend;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(250, 247, 244);
        ClientSize = new Size(960, 640);
        Controls.Add(pnlSidebar);
        Controls.Add(pnlHeader);
        Controls.Add(flowChat);
        Controls.Add(pnlInput);
        MinimumSize = new Size(800, 520);
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Ask VBC - Student Assistant";
        pnlSidebar.ResumeLayout(false);
        pnlSidebar.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        pnlInput.ResumeLayout(false);
        pnlInput.PerformLayout();
        ResumeLayout(false);
    }

    private Panel pnlSidebar;
    private Label lblTitle;
    private Label lblSubtitle;
    private Label lblTopics;
    private RoundButton btnAdmissions;
    private RoundButton btnVisa;
    private RoundButton btnExams;
    private RoundButton btnTimetable;
    private RoundButton btnCampus;
    private Label lblLanguage;
    private RoundButton btnEn;
    private RoundButton btnLt;
    private Panel pnlHeader;
    private Label lblHeader;
    private Label lblHeaderSub;
    private FlowLayoutPanel flowChat;
    private RoundPanel pnlInput;
    private TextBox txtInput;
    private RoundButton btnSend;
}