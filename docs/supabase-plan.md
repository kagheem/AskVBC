# Ask VBC: chat history with Supabase

Status: draft, 29 December 2026. The database script is written and tested on a local test database (`npm test` in the `supabase` folder).
Nothing is created in Supabase yet, and the app does not use it yet.

## How it will work

1. A student can use the app **without signing in**. Then nothing is saved.
2. To keep chats, the student signs in with their VBC email and a 6-digit code. There is no password.
3. Each question and answer is saved in the current chat. The student can reopen, rename or delete chats.
4. Chats that were not used for 90 days are deleted automatically.
5. If Supabase is down, the app still answers. Only saving stops.

## Tables

**`chats`**: one row per conversation

| Column | Meaning |
|---|---|
| `id` | Chat number (random, cannot be guessed) |
| `user_id` | The student who owns it, filled in by the database |
| `title` | First question, shortened (up to 120 characters) |
| `created_at`, `updated_at` | Set by the database. `updated_at` puts the newest chat first |

**`messages`**: one row per question and its answer

| Column | Meaning |
|---|---|
| `chat_id` | Which chat it belongs to |
| `question`, `answer` | The text (up to 1000 and 4000 characters) |
| `language` | `EN` or `LT` |
| `source` | Who answered: `Kie`, `Ollama`, `PlainFaq` or `NotSure` |
| `card_id` | The `Id` in `faq.json`, empty when no card was used |

Staff get one extra list, `private.unanswered_questions`: questions the bot could not answer, by week,
without the student. It is only visible in the Supabase dashboard. A student may still type a name into
a question, so treat the list as confidential.

## Who can do what

| | Not signed in | Student, own chats | Student, other chats | Project admin |
|---|---|---|---|---|
| Read chats and messages | No | Yes | No | Yes |
| Start a chat, add messages | No | Yes | No | Yes |
| Rename a chat | No | Yes | No | Yes |
| Change a saved answer | No | No | No | Yes |
| Delete a chat | No | Yes | No | Yes |

Anyone with admin access to the Supabase project can read every chat, so keep that group small.

In this first version the app itself saves the messages, so a technical student could save a false answer
in **their own** history. A saved chat or PDF is therefore not official proof of what the college said.
Step 5 below fixes this.

## Sign-in settings (Supabase dashboard)

- **Email template:** put `{{ .Token }}` in both "Magic link or OTP" and "Confirm sign up", so students get a code and not a link.
- **Only VBC addresses:** Authentication > Hooks > Before User Created > `private.check_sign_up`.
  The list is in `private.allowed_email_domains`.
- **Your own email sender (SMTP) is required.** The built-in one sends 2 emails per hour, and only to members of the project team.
- **Limits per internet address:** 30 code requests and 30 code checks per 5 minutes. Students on college Wi-Fi may
  share one address, so raise this before a big launch.

## Keys

| Key | Where it goes |
|---|---|
| Project URL and publishable key (`sb_publishable_...`) | `appsettings.json`. Safe to share, because the rules above protect the data |
| Secret key (`sb_secret_...`) | **Never** in the app, in GitHub or in a chat |
| Kie.ai key | Stays in Windows for now, moves to Supabase in step 5 |

Do not use the old `anon` and `service_role` keys: Supabase is retiring them in early 2027.

## Privacy (check with the college)

- Tell students before they sign in: what is saved, why, for how long, and who can read it.
- The college should confirm that it agrees, and who is responsible for the data (GDPR).
- Choose an EU region for the project.
- Do not save answers from the "emotional support" and "report discrimination or misconduct" cards. The app will skip them.
- When a student account is deleted, its chats are deleted too.

## Build order

1. Create the Supabase project (EU region) and run the two scripts in `supabase/migrations`, in order.
2. Sign-in window in the app. The sign-in is stored encrypted for the Windows user. "Sign out" is always visible.
3. Save chats, the list on the left, "New chat" (also clears the AI's memory), and delete.
4. "Save as PDF" for any chat.
5. Move the Kie.ai key into a Supabase Edge Function. It calls Kie.ai, saves the messages itself, and limits
   questions per student so nobody can use up the credits. Do this **before** giving the app to students.

## Costs

The free plan is enough to build and test. Supabase pauses free projects after about a week with little use, for
example in the summer holidays, so plan for a paid plan when real students use it.

## Open questions for the college

1. Which email endings do students have? The script allows `kolegija.lt` and `vvk.lt`, which are the ones on the website.
2. Which email service may the app use to send the codes?
3. Is 90 days right?
4. Who may see the Supabase dashboard?
