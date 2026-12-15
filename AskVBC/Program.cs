namespace AskVBC
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            SupabaseSettings settings = SupabaseSettings.Load();

            // supabase.json still has the example values: run the chat without login,
            // so the team can keep testing the FAQ before Supabase is set up
            if (!settings.IsFilledIn)
            {
                MessageBox.Show(
                    "Supabase is not set up yet (supabase.json has example values).\n\n" +
                    "The app will open WITHOUT login. This is only for testing.",
                    "Ask VBC - developer mode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Application.Run(new Form1());
                return;
            }

            var auth = new SupabaseAuth(settings);
            string language = "EN";

            // Login window -> chat window. If the student logs out, show the login window again.
            while (true)
            {
                UserSession session;
                using (var login = new LoginForm(auth, language))
                {
                    if (login.ShowDialog() != DialogResult.OK || login.Session == null)
                    {
                        return; // the login window was closed: quit the app
                    }

                    session = login.Session;
                    language = login.Language;
                }

                using var chat = new Form1(auth, session, language);
                Application.Run(chat);

                if (!chat.LoggedOut)
                {
                    return; // the chat window was closed: quit the app
                }

                language = chat.Language;
            }
        }
    }
}
