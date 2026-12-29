# Ask VBC

A Windows chat app that answers common student questions at Vilnius Business College (VBC), in English and Lithuanian.

It only answers from a checked list of 46 questions and answers. When nothing in the list fits, it says so and gives a contact instead of guessing.

This is a student project, not an official college service.

| English | Lithuanian |
|---|---|
| ![A chat in English about tuition fees](docs/images/chat-en.png) | ![A chat in Lithuanian about holidays](docs/images/chat-lt.png) |

## What it does

- Answers typed questions about admissions, visas, exams, the timetable and campus life
- Understands short follow-ups, such as "and for IT?"
- Offers quick topic buttons with ready questions
- Switches between English and Lithuanian
- Still answers without internet or AI, using a keyword search

## How it works

```mermaid
flowchart TD
    Q[Student asks a question] --> K{Kie.ai reads all FAQ cards<br/>and picks one}
    K -->|No card fits| N[Not sure: show the contact]
    K -->|Card found| S{Safety check}
    S -->|Safe| A[Show the answer]
    S -->|Not safe: keep the card| O{Ollama rewrites<br/>the FAQ answer}
    K -->|No key, no internet, too slow| W{Keyword search<br/>finds a card}
    W -->|Nothing found| N
    W -->|Card found| O
    O -->|Works and is safe| A
    O -->|Fails, or not safe| P[Show the plain FAQ answer]
```

This is a simple form of **RAG** (retrieval-augmented generation): the AI gets the college's own text together with the question and must answer from it. There is no vector search, because all 46 cards fit into one request. With hundreds of cards, a search step before the AI would make sense.

The **safety check** compares every AI answer with the FAQ card. It rejects new numbers, days or months, answers that are much too long, and phrases that show the AI is talking about its instructions.

## Run it

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/nassimkachkach/AskVBC.git
cd AskVBC
dotnet run --project AskVBC
```

The app works like this straight away, with the keyword search. The two AI services are optional.

### Kie.ai (online)

1. Create a key at [kie.ai](https://kie.ai). It uses paid credits.
2. Save it as a Windows environment variable called `KIE_API_KEY`. Search Windows for "environment variables", choose **Edit environment variables for your account**, then **New**.
3. Restart the app.

Never put the key in the code or in `appsettings.json`: this repository is public.

### Ollama (on your own computer)

Install [Ollama](https://ollama.com), then download the model:

```powershell
ollama pull qwen3.5:4b
```

Ollama is only used for English answers by default.

## Settings

These are in [`AskVBC/appsettings.json`](AskVBC/appsettings.json):

| Setting | Meaning |
|---|---|
| `AiMode` | `Both`, `Kie`, `Ollama` or `Off` |
| `RememberQuestions` | How many earlier questions are sent along, `0` to turn the memory off |
| `TimeoutSeconds` | How long to wait before trying the next step |
| `UseInLithuanian` | Whether this AI may answer in Lithuanian |

## Change the questions and answers

Everything is in [`AskVBC/faq.json`](AskVBC/faq.json). One card looks like this:

```json
{
  "Id": 38,
  "Topic": "Campus",
  "QuestionEn": "Is there Wi-Fi at the College?",
  "QuestionLt": "Ar Kolegijoje yra Wi-Fi?",
  "AnswerEn": "Yes. The student network is called VVK_Stud. Ask the staff for the password.",
  "AnswerLt": "Taip. Studentų tinklas vadinasi VVK_Stud. Slaptažodžio teiraukitės darbuotojų.",
  "Keywords": ["wifi", "internet", "network", "tinklas"],
  "Contact": "Studies Department: info@kolegija.lt"
}
```

`Id` must be unique, and `Topic` is `Admissions`, `Visa`, `Exams`, `Timetable` or `Campus`. Run the tests afterwards: they find missing texts, double numbers and cards that the keyword search cannot find.

The content comes from the college website, [for applicants](https://www.kolegija.lt/en/for-applicants/) and [for students](https://www.kolegija.lt/en/for-students/), in December 2026. Prices and dates change, so check them every year.

## Tests

```powershell
dotnet test
```

These need no internet, no key and no credits: small fake servers play Kie.ai and Ollama.

| Test file | What it checks |
|---|---|
| `FaqCardTests` | Every card is complete in both languages |
| `KeywordSearchTests` | Everyday wording, typos and Lithuanian without special letters |
| `AnswerSafetyTests` | Answers with invented facts are rejected |
| `AnswerChainTests` | Kie.ai, then Ollama, then the plain answer, including errors and slow replies |
| `MemoryTests` | Only the last few questions are remembered |
| `AppSettingsTests` | Missing or broken settings |
| `TopicButtonTests` | Only one topic list is open at a time |
| `LiveKieTests` | Real questions to the real Kie.ai, skipped by default |

The live tests need the key and use a few credits:

```powershell
$env:ASKVBC_LIVE_TESTS = "1"
dotnet test --filter LiveKieTests
Remove-Item Env:ASKVBC_LIVE_TESTS
```

The database rules have their own tests, which need [Node.js](https://nodejs.org):

```powershell
cd supabase
npm install
npm test
```

## Project structure

| Path | Purpose |
|---|---|
| `AskVBC/Form1.cs` | The chat window |
| `AskVBC/AnswerService.cs` | Decides who answers, and keeps the short memory |
| `AskVBC/KieService.cs`, `OllamaService.cs` | Talk to the two AI services |
| `AskVBC/AnswerSafety.cs` | The safety check |
| `AskVBC/FaqService.cs`, `faq.json` | The questions and answers, and the keyword search |
| `AskVBC.Tests/` | The tests |
| `supabase/`, [`docs/supabase-plan.md`](docs/supabase-plan.md) | Planned chat history: database script, tests and plan |

## Privacy

With Kie.ai switched on, the student's question and the last few questions and answers are sent to Kie.ai, an outside company. Students should not type personal data. Set `AiMode` to `Ollama` or `Off` to keep everything on the computer. The app itself saves no chats: they are gone when it closes.

## Known limits

- The safety check finds wrong numbers and dates, but not every possible mistake in wording.
- The keyword search is simpler than the AI and can pick the wrong card for unusual questions.
- Kie.ai usually needs about 4 to 5 seconds per answer, sometimes up to 10.
- The Ollama step is tested with a fake server, not yet with the real model.
- Chat history is only planned. The app does not use Supabase yet.
