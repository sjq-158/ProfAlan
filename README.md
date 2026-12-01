# ProfAlan

An automata theory and formal languages studio for learning, simulation and assessment.
Build DFAs, NFAs, PDAs and Turing machines graphically or as transition tables, step through
every configuration, check grammars and regular expressions, and solve automatically graded problems
graded against visible and hidden test cases.

All definitions, configurations and acceptance conditions follow Lewis & Papadimitriou,
*Elements of the Theory of Computation*, 2nd edition.

Built with Blazor WebAssembly (.NET 10), Tailwind CSS v4 and Supabase (PostgreSQL + Auth).

## Features

| Area | Route | What it does |
| --- | --- | --- |
| Landing | `/` | Introduction, a live DFA preview, links into every area |
| Auth | `/login`, `/register` | Supabase email/password auth with Student and Instructor roles |
| Playground | `/playground` (also `/sandbox`) | Empty-by-default graphical and tabular builders, runtime tests, a video-style step player, DFA/NFA/PDA/TM/CFG/Regex checkers, saved machines and recent runs |
| Quizzes | `/quizzes` (also `/dashboard`), `/quizzes/create`, `/quizzes/{id}/solve` | Home after sign-in. Instructors create classes with a join code and add levels; students join a class and work through its Duolingo-style path. Each level has a warm-up and a build step graded on visible and hidden test cases |
| Tutorials | `/tutorials` (also `/study`), `/tutorials/{topic}` | Animated lessons with a topic sidebar, worked examples, a one-attempt check per topic, and the "Ask ProfAlan" chatbot opened and closed from a chat button |

Formal conventions in the engines:

- **DFA** `M = (K, Σ, δ, s, F)` with δ total. A partial δ is reported as an error, and the checker can add a dead state.
- **NFA** `Δ ⊆ K × Σ* × K`, so an arrow may read a whole string or e.
- **PDA** `M = (K, Σ, Γ, Δ, s, F)`. Accepts iff `(s, w, e) ⊢* (p, e, e)` with `p ∈ F`, which means final state *and* empty stack.
- **TM** machines are drawn as **combined machines**, the notation used in class. Each node runs basic machines in order: `R` and `L` move one cell, `R#` and `L#` move until the head is on `#`, `E` erases the tape, `SL`/`SR` shift, `C` copies, and a symbol such as `a`, `Y` or `N` is written. The start node is marked `>`, and a node can be a sequence such as `R# E Y R`. A power repeats a move as in the notes (`R²#` is `R# R#`; `R^2#` also works), and an arrow labelled `σ` is taken on any symbol except `#` and remembers it, so a later `σ` node writes it back. After a node runs, the scanned symbol picks the arrow labelled with it (an unlabelled arrow means any symbol); the machine halts when no arrow matches. The tape starts as `#w#` with the head on the last `#`, and a decider leaves `Y` or `N`. The blank is written `#` everywhere, as in class. The playground always draws Turing machines this way; machines saved in the older δ-table form still open and run from the library.
- **Diagrams** use compact notation: DFA/NFA/PDA states are small dots with the name underneath and a ring for final states, and the start state is marked `>`. The canvas is infinite: scroll to zoom at the cursor, drag empty space to pan, and use the zoom bar to fit the diagram. Shapes or basic machines can be dragged in from the palette, and a selected node's `+` handle can be dragged to another node to add an arrow.
- **Guided tour:** the Playground opens a step-by-step walkthrough on the first visit (and from **How it works**) that spotlights each part of the screen, with Previous and Next buttons. Some steps are interactive and tick off when you add a machine, draw an arrow or run a string.
- **Worked examples in every topic:** each tutorial topic shows the same problems (starts with, ends with and contains a pattern, and their negations, including the class examples aaa, aba and bbba, typed into the pattern box) in that topic's own form: member lists, a regular expression, a DFA, an NFA, a grammar, a PDA or a Turing machine. Negated regular expressions and grammars are derived from the DFA (state elimination, one variable per state), and tests check every form against the definition on all strings up to length 6–7. "Test a string" always runs the representation shown above it (the diagram, expression or grammar), never a stored answer.
- **Functions you can use:** the Turing machine tutorial includes a reference for L#, R#, Erase, Shift Left, Shift Right and Copy, each drawn in the layout of the class notes from L, R, writes and σ arrows (Copy is `> L# R --σ--> # R²# σ L²# σ`), with a before/after tape. Tests check that every drawing behaves exactly like the built-in function.
- **Regex** writes union as `+` (and also accepts `∪` or `|`), `e` for the empty string and `∅` for the empty language.
- **CFG** variables are A–Z and the first left-hand side is the start symbol. Membership is decided with an Earley parser.

## Running locally

Prerequisites: .NET 10 SDK and Node.js 20+.

```bash
cd ProfAlan        # run commands from the folder that contains ProfAlan.csproj
npm install        # Tailwind CLI; the build also runs this if node_modules is missing
dotnet watch       # builds the CSS, then serves http://localhost:5039
```

From a parent folder, pass the project explicitly: `dotnet watch --project ProfAlan/ProfAlan.csproj`.
In VS Code, press **F5** (configuration "ProfAlan (run and open browser)") or run the default build
task **ProfAlan: run with hot reload** (Ctrl+Shift+B).

Without Supabase settings the app runs in **demo mode**: accounts, saved machines, quizzes and
submissions are kept in the browser's localStorage. Demo accounts in the same browser share classes, so you can register an instructor, create a class, then register a student and join it with the code.

### Connecting Supabase

Settings are never committed. Each build runs `scripts/write-config.mjs`, which writes the
git-ignored `wwwroot/appsettings.json` from environment variables or from a local `.env` file.

1. Copy `.env.example` to `.env`, then fill in `SUPABASE_URL` and `SUPABASE_ANON_KEY`. Find both in the dashboard under **Project Settings → API Keys**. Either the legacy anon key or the newer publishable key works. On a host such as Vercel or Netlify, set the same two variables in the build environment instead.
2. Open **SQL Editor** in the dashboard and run the migrations in order: [`20261127000000_profalan_schema.sql`](supabase/migrations/20261127000000_profalan_schema.sql), then [`20261130000000_classes.sql`](supabase/migrations/20261130000000_classes.sql). With the Supabase CLI you can instead run `npx supabase link --project-ref <ref>` and then `npx supabase db push`.
3. Under **Authentication → URL Configuration**, add your app origins (for example `http://localhost:5039/**` and your deployed URL) to the Redirect URLs. Confirmation emails link back to `/login`, which signs the user in automatically.
4. Run `dotnet watch`. The build log prints which mode was configured.

The anon key is public by design. Row level security protects the data:

- Users only see their own machines and runs.
- Only instructors create classes and publish levels to them. Students join through the `join_class` function and can only read their own classes and those classes' published levels. Students' practice problems stay private.
- Hidden test cases can be read only by the quiz author. Class members receive them only through the `grading_cases` function at submit time.
- Students see their own submissions. Authors see every submission to their quizzes.

### AI assistant (Tutorials)

ProfAlan uses **Google Gemini** on the free tier for the "Ask ProfAlan" helper beside every tutorial, and for **Draft with AI** in the level creator, which offers two tools. It calls the rolling aliases `gemini-flash-lite-latest` and `gemini-flash-latest`, so a model retirement does not break the app.

- **Practice problem generator:** Gemini drafts a formal-language problem in textbook notation, a reference regular expression or grammar, a hint, and a suite of visible and hidden test cases. ProfAlan does not trust the AI. It drops test strings outside Σ and duplicates, then checks every expected accept/reject against the reference answer with its own regex and Earley engines. If the two disagree, ProfAlan asks again, up to three times. A problem that still disagrees is marked **Needs review** with the disputed rows highlighted, instead of being shown as verified.
- **Language explainer:** given a regex, grammar or set-builder description, Gemini summarises the language and lists short members and non-members. ProfAlan re-checks each example and strikes out any the AI got wrong.

The assistant works for every visitor without asking for an API key. The project's key is never shipped to the browser and never committed: it is stored as a Supabase secret and used only by the [`gemini` Edge Function](supabase/functions/gemini/index.ts), which forwards requests to Google.

The "Ask ProfAlan" chatbot is protected against prompt injection in layers, both in the app and again in the Edge Function, so a direct call to the function cannot skip them:

- The tutor's rules are sent as a separate system instruction; the conversation is sent as user/model turns, never mixed into the rules.
- Every student message is cleaned (control and zero-width characters removed, full-width letters folded, length capped) and sealed between `<student_message>` delimiters as untrusted data; delimiter tags smuggled into a message are refused.
- Messages that try to override, replace or reveal the instructions (for example "ignore previous instructions", "you are now…", "show your system prompt", fake `system:` lines, leetspeak variants) are refused before any request is made.
- The rules contain a secret marker; any reply that contains it, or otherwise quotes the rules, is replaced with a refusal.
- The server ignores any system instruction sent by the client and builds its own, and outside chat it only accepts schema-constrained JSON requests, so the endpoint cannot be used as an unguarded chatbot.

`PromptGuardTests` and a server harness cover these checks. No filter can promise that a language model will never be tricked, but each layer has to fail before an attack works, and the tutor can only ever answer questions about this course.

To set it up, add `GEMINI_API_KEY` (a free key from Google AI Studio) to your local `.env`, then run:

```bash
npm run ai:deploy   # logs in to Supabase if needed, stores the key as a secret, deploys the function
```

## Deploying to Vercel

[`vercel.json`](vercel.json) builds the app with [`scripts/vercel-build.sh`](scripts/vercel-build.sh), which installs the .NET 10 SDK (Vercel's build image only has Node), writes `appsettings.json` from the environment, and publishes to `publish/wwwroot`. Every route falls back to `index.html` so deep links work.

1. In Vercel, **Add New → Project** and import this GitHub repository. Leave the framework preset as **Other**; `vercel.json` supplies the commands.
2. Under **Settings → Environment Variables**, add `SUPABASE_URL` and `SUPABASE_ANON_KEY` (the same values as your local `.env`). Without them the deployment runs in demo mode.
3. In Supabase, under **Authentication → URL Configuration**, add the Vercel domain (for example `https://your-app.vercel.app/**`) to the Redirect URLs so confirmation emails return to the deployed app.

Every push to `main` redeploys automatically, and pull requests get preview deployments. Locally, `dotnet watch` reloads the app as you save, so a change shows up locally right away and on Vercel once it is pushed.

## Tests

```bash
dotnet test tests/ProfAlan.Tests
```

The domain layer is plain C#, so the test project compiles it directly. The tests cover the DFA, NFA, PDA and TM engines, regex parsing and equivalence, Earley membership, leftmost derivations and the grammar-to-PDA construction.

## Project structure

The code is organised as vertical slices by feature. The formal machinery sits in a framework-free `Domain` layer.

```
Domain/                     Pure C#: no Blazor, no I/O
  Automata/                 Automaton model, DfaEngine, NfaEngine, PdaEngine, TuringEngine, MachineSchemaEngine, PatternMachines
  Regular/                  RegexParser, EpsilonNfa (Thompson), LanguageComparer
  Grammars/                 ContextFreeGrammar, EarleyRecognizer, DerivationTracer, GrammarToPda
Features/
  Auth/                     Pages, AuthSession (AuthenticationStateProvider), Supabase and demo gateways
  Automata/                 Playground page, StateDiagram, TransitionGrid, ExecutionPanel, RuntimeTests, checkers, library storage
  Quizzes/                  Class path, lesson and editor pages, QuizGrader.EvaluateTestCases, classroom and quiz repositories
  Tutorials/                Tutorial pages, TutorialLibrary, illustrations, TutorChat, GeminiClient, ProblemVerifier
  Home/                     Landing, features and about pages
Shared/                     Layouts, nav bar, icons, toasts, browser storage, Supabase REST client
supabase/                   Migrations with RLS (schema, classes), the gemini Edge Function
tests/ProfAlan.Tests/       xUnit tests for the domain layer
```

Each slice keeps its own `Pages/`, `Components/`, `Services/` and `Models/` folders.

## Design

- One color scheme: white cards on a light gray surface, black ink, gray borders and muted text, and red for errors and highlights. Accepted results stay green.
- Type: Cooper BT for display headings, Inter for UI text, Fira Code for alphabets, tuples, states and tapes. Cooper BT is a commercial font and is used when it is installed locally; otherwise headings fall back to Cooper Black, then Fraunces.
- All icons are inline SVG.

## Known limitations

- Grading runs in the browser. Hidden strings never appear in the UI, but they do reach the solver's browser during grading, and submitted scores are computed client-side. For high-stakes exams, move `QuizGrader` into a Supabase Edge Function.
- The Student/Instructor role is chosen at sign-up. A production deployment should approve instructors.

## Commit convention

Commits follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/): `feat(scope): …`, `fix(scope): …`, `refactor`, `test`, `docs`, `build` and `chore`.
