# ProfAlan

An automata theory and formal languages studio for learning, simulation and assessment.
Build DFAs, NFAs, PDAs and Turing machines graphically or as transition tables, step through
every configuration, check grammars and regular expressions, practise on ten questions for each of the
fourteen topics, and answer class questions that the teacher checks and scores.

All definitions, configurations and acceptance conditions follow Lewis & Papadimitriou,
*Elements of the Theory of Computation*, 2nd edition.

Built with Blazor WebAssembly (.NET 10), Tailwind CSS v4 and Supabase (PostgreSQL + Auth).

## Features

| Area | Route | What it does |
| --- | --- | --- |
| Landing | `/` | Introduction, a live DFA preview, links into every area |
| Auth | `/login`, `/register`, `/forgot-password`, `/reset-password` | Supabase email/password auth with Student and Instructor roles, password confirmation on sign-up, and a forgot-password flow: Supabase emails a one-time link that opens `/reset-password`, where the user chooses a new password. In demo mode, with no email, the password is reset on the forgot-password page |
| Playground | `/playground` (also `/sandbox`) | Empty-by-default graphical and tabular builders with the checker and formal definition beside the diagram and the runtime tests below it, a Play button in the builder's header that asks for a string and then plays it like the tutorial animation, with restart, previous, pause, next, skip to the end, speed and stop controls (a token runs along each arrow taken, the input is crossed off under the diagram, and the result shows as a pill), DFA/NFA/PDA/TM/CFG/Regex checkers, and saved machines (save, save as copy, rename, delete). Every deletion, and replacing a machine with a blank one or an example, asks first in a confirmation dialog. **Practice Questions** (`?kind=problems`) lists ten questions for each of the fourteen topics, based on the review notes; an item opens in a three-pane workspace (problem and item navigation, the answer with Run tests and Check answer, and test cases or the Help Bot). **Language Builder** (`?kind=builder`) turns a typed definition into every model |
| Classes | `/classes` (also `/dashboard`), `/classes/{id}`, `/classes/{id}/activities/{id}`, `/classes/{id}/questions/...` | Home after sign-in. Teachers create classes, share the join code, manage the roster, create activities, each with its own screen where its questions are added, worth points, each filed under one of the fourteen topics with an alphabet typed as a, b and an optional answer key defined as a language, check every answer by hand and see a class performance summary. Students join with the code, answer, and see their marks and feedback |
| Tutorials | `/tutorials` (also `/study`) shows an overview of every topic; `/tutorials/{topic}` | Seven topics holding lessons L1–L14 (shown by title), each with a live demo, worked examples, a one-attempt check, and the "Ask ProfAlan" chatbot opened and closed from a chat button |

Formal conventions in the engines:

- **DFA** `M = (K, Σ, δ, s, F)` with δ total. A partial δ is reported as an error, and the checker can add a dead state.
- **NFA** `Δ ⊆ K × Σ* × K`, so an arrow may read a whole string or e.
- **PDA** `M = (K, Σ, Γ, Δ, s, F)`. Accepts iff `(s, w, e) ⊢* (p, e, e)` with `p ∈ F`, which means final state *and* empty stack. PDAs are built in the Δ table and shown as their formal definition, with what each transition does to the stack, not as a diagram. Grammars are likewise shown as `G = (V, Σ, R, S)` with a step-by-step derivation, without a parse tree drawing.
- **TM** machines are drawn as **combined machines**, the notation used in class. Each node runs basic machines in order: `R` and `L` move one cell, `R#` and `L#` move until the head is on `#`, `E` erases the tape, `SL`/`SR` shift, `C` copies, and a symbol such as `a`, `Y` or `N` is written. The start node is marked `>`, and a node can be a sequence such as `R# E Y R`. Nodes and arrows are typed into text boxes, and the palette adds `R# E Y R`, `R# E N R`, `E Y R`, `E N R`, `Y`, `N` and `I` (a unary tally, for arithmetic such as Iⁿ+Iᵐ → Iⁿ⁺ᵐ). L# and R# are printed with a subscript #, and head moves in the δ-table form are written L and R. A power repeats a move as in the notes (`R²#` is `R# R#`; `R^2#` also works), and an arrow labelled `σ` is taken on any symbol except `#` and remembers it, so a later `σ` node writes it back. After a node runs, the scanned symbol picks the arrow labelled with it (an unlabelled arrow means any symbol); the machine halts when no arrow matches. The tape starts as `#w#` with the head on the last `#`, and a decider leaves `Y` or `N`. The blank is written `#` everywhere, as in class. The playground always draws Turing machines this way; machines saved in the older δ-table form still open and run from the library.
- **Diagrams** use compact notation: DFA/NFA/PDA states are small dots with the name underneath and a ring for final states, and the start state is marked `>`. The canvas is infinite: scroll to zoom at the cursor, drag empty space to pan, and use the zoom bar to fit the diagram. Shapes or basic machines can be dragged in from the palette, and, as in draw.io, pointing at a node shows a blue arrow on each side: drag one onto another node to connect them (the target lights up), drop it on empty space to add a connected node, or click it to add one in that direction. Arrows are straight unless two would overlap or a line would cross a state, as in the notes. In Turing machine notation an arrow leaves a node from its last machine and points at its first, so an arrow into `R# E N R` ends at R#. A Turing machine's Σ is typed in the builder's header. The canvas has the usual editing keys: Ctrl+Z and Ctrl+Y (or Ctrl+Shift+Z) undo and redo, Ctrl+C, Ctrl+X and Ctrl+V copy, cut and paste states with the arrows between them (also into another machine), Ctrl+D duplicates, Ctrl+A selects every state, Shift+click adds to the selection, and the arrow keys move it (Cmd in place of Ctrl on a Mac); the ? button lists them. A selected arrow has a dot that can be dragged to curve it and double-clicked to straighten it. The formal definition lists δ as a table with columns q, σ and δ(q, σ).
- **Guided tour:** the Playground opens a step-by-step walkthrough once per login (and anytime from **How it works**); going to another page and back does not show it again until the next sign-in. It spotlights each part of the screen, with Previous and Next buttons. Some steps are interactive and tick off when you add a machine, draw an arrow or run a string.
- **Worked examples in every topic:** each tutorial topic shows the same problems (starts with, ends with and contains a pattern, and their negations, including the class examples aaa, aba and bbba, typed into the pattern box) in that topic's own form: member lists, a regular expression, a DFA, an NFA, a grammar, a PDA or a Turing machine. Negated regular expressions and grammars are derived from the DFA (state elimination, one variable per state), and tests check every form against the definition on all strings up to length 6–7. "Test a string" always runs the representation shown above it (the diagram, expression or grammar), never a stored answer.
- **Functions you can use:** the Turing machine tutorial includes a reference for L#, R#, Erase, Shift Left, Shift Right and Copy, each drawn in the layout of the class notes from L, R, writes and σ arrows (Copy is `> L# R --σ--> # R²# σ L²# σ`), with a before/after tape. Tests check that every drawing behaves exactly like the built-in function.
- **Regex** writes union as `+` (and also accepts `∪` or `|`), `e` for the empty string and `∅` for the empty language.
- **NFAs from a definition** read whole strings on their arrows: `starts with aa and ends with bb` is q0 -aa→ q1 (looping on a, b) -bb→ q2. Conditions joined by and run side by side, and + and concatenation join parts with e-arrows.
- **Typed languages:** the Language Builder reads definitions as they are written in class, such as `starts with aa and ends with bb`, `contains aa or bb`, `at least 4 a's`, `the number of b's is divisible by 3`, `|w| ≤ 3`, `starts with bab or ends with aba`, `(starts with a)(|w| is even)` for a concatenation, or a regular expression such as `aa(a + b)*bb`.
- **Turing machine problems** cover regular languages, the non-regular aⁿbⁿ, unary addition (checked by the tape the machine leaves) and boolean operations: a union, an intersection and a complement.
- **Languages by rules:** a language can be defined by conditions (starts with, ends with, contains and their negations, at least / at most / exactly N occurrences, even or odd counts, counts or |w| divisible by N, |w| bounds). Conditions in a group must all hold, a condition may list several strings (or), and groups are joined by union `+` or concatenation, with concatenation binding tighter. The rule compiles to a minimal DFA (KMP matchers, product construction, subset construction for concatenation), and from it to a regular expression (state elimination), a regular grammar, a PDA and a Turing machine in the class notation. Every form is tested against the definition.
- **Lessons L1–L14** sit inside the seven topics: L1, L6 and L7 under regular expressions; L2, L8, L9 and L10 under DFAs; L3, L4 and L5 under NFAs; L11 and L12 under grammars; L13 under PDAs; L14 under Turing machines. Each has a demo that computes from what the student types: subset construction with e-closures, state elimination step by step, Thompson's construction, closure properties, a DFA as code, the pumping game, derivations, PDAs and Turing machines.
- **Checkers** re-check after every edit, and each has a **Check now** button and an **Auto** switch for checking only on demand.
- **Diagrams** can be shown full screen, and states can be dragged even in read-only diagrams. Dead states are called dead states, as in the notes.
- **Sidebars** in the Playground and Tutorials are hidden by default: point at the left edge to slide one out, and it hides again when the pointer leaves. The pin button keeps it open. On phones it folds into a menu.
- **Canvas help** sits behind the **?** button at the end of the diagram toolbar, and the panel for a selected state or arrow can be dragged by its header and resized from its corner.
- **Dark mode** follows the system until the sun/moon switch is used; the choice is remembered.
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

Without Supabase settings the app runs in **demo mode**: accounts, saved machines, classes, questions and
answers are kept in the browser's localStorage. Demo accounts in the same browser share classes, so you can register a teacher (Instructor), create a class, create an activity and add a question to it, then register a student, join with the code and answer it, and sign back in as the teacher to check it.

### Connecting Supabase

Settings are never committed. Each build runs `scripts/write-config.mjs`, which writes the
git-ignored `wwwroot/appsettings.json` from environment variables or from a local `.env` file.

1. Copy `.env.example` to `.env`, then fill in `SUPABASE_URL` and `SUPABASE_ANON_KEY`. Find both in the dashboard under **Project Settings → API Keys**. Either the legacy anon key or the newer publishable key works. On a host such as Vercel or Netlify, set the same two variables in the build environment instead.
2. Open **SQL Editor** in the dashboard and run the migrations in order: [`20261127000000_profalan_schema.sql`](supabase/migrations/20261127000000_profalan_schema.sql), then [`20261130000000_classes.sql`](supabase/migrations/20261130000000_classes.sql), then [`20261203000000_class_questions.sql`](supabase/migrations/20261203000000_class_questions.sql), then [`20261205000000_class_activities.sql`](supabase/migrations/20261205000000_class_activities.sql). The third replaces the old quiz tables with class questions and answers, so it drops `quizzes`, `quiz_test_cases` and `submissions`. The fourth adds activities and a topic for each question, renames the teacher columns to `teacher_id` and `teacher_name` so every table names the teacher `teacher_id` and the student `student_id`, and moves any existing questions into one activity per class. With the Supabase CLI you can instead run `npx supabase link --project-ref <ref>` and then `npx supabase db push`.
3. Under **Authentication → URL Configuration**, add your app origins (for example `http://localhost:5039/**` and your deployed URL with `/**`) to the Redirect URLs. Confirmation emails link back to `/login`, which signs the user in automatically, and password reset emails link to `/reset-password`. Supabase's built-in email service sends only a few emails per hour; for a class, set up custom SMTP under **Authentication → Emails**.
4. Run `dotnet watch`. The build log prints which mode was configured.

The anon key is public by design. Row level security protects the data:

- Users only see their own machines and runs.
- Only instructors create classes, and only a class's teacher adds, edits or deletes its activities and questions, and every question must belong to an activity of the same class. Students join through the `join_class` function and read only their own classes and those classes' published questions.
- Answer keys live in their own table that only the class teacher can read.
- Students read only their own answers and write them through `submit_answer`, which refuses changes once the teacher has checked them. Teachers mark answers through `check_answer`, which accepts points only from 0 to the question's value, so a student can never set their own points.

### AI assistant (Tutorials)

ProfAlan uses **Google Gemini** on the free tier for the "Ask ProfAlan" chatbot on the tutorial pages (opened and closed with the chat button) and for **Draft with AI** in the question editor. Nobody is asked for a key: requests go through the [`gemini` Edge Function](supabase/functions/gemini/index.ts), which holds the project's key as the Supabase secret `GEMINI_API_KEY`, so the key never reaches the browser or the repository. Deploy or update it with `npx supabase functions deploy gemini --project-ref <ref> --no-verify-jwt`, after setting the secret with `npx supabase secrets set GEMINI_API_KEY=<key> --project-ref <ref>`. It calls the rolling aliases `gemini-flash-lite-latest` and `gemini-flash-latest`, so a model retirement does not break the app.

- **Draft with AI:** Gemini drafts a question in textbook notation, a reference answer, a hint and example strings. ProfAlan drops strings outside Σ and duplicates, then checks every expected verdict against the reference with its own regex and Earley engines, and asks again (up to three times) if they disagree. The teacher reviews it in the question editor and sets the points.
- **Language explainer:** given a regex, grammar or set-builder description, Gemini summarises the language and lists short members and non-members. ProfAlan re-checks each example and strikes out any the AI got wrong.
- **Token use** stays small: the tutor's rules are short, only the last six turns are sent, earlier replies are trimmed, and answers are capped.

The chatbot only discusses automata theory and formal languages, and it is protected against prompt injection in layers, in the app and again in the Edge Function, so calling the function directly cannot skip them:

- The tutor's rules are sent as a separate system instruction; the conversation is sent as user/model turns, never mixed into the rules.
- Every student message is cleaned (control and zero-width characters removed, full-width letters folded, length capped) and sealed between `<student_message>` delimiters as untrusted data; delimiter tags smuggled into a message are refused.
- Messages that try to override, replace or reveal the instructions (for example "ignore previous instructions", "you are now…", "show your system prompt", fake `system:` lines, leetspeak variants) are refused before any request is made.
- The rules contain a secret marker; any reply that contains it, or otherwise quotes the rules, is replaced with a refusal.
- The server ignores any system instruction sent by the browser and builds its own, and outside chat it only accepts schema-constrained JSON requests, so the endpoint cannot be used as a general chatbot.

`PromptGuardTests` cover these checks. No filter can promise that a language model will never be tricked, but each layer has to fail before an attack works.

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

The domain layer is plain C#, so the test project compiles it directly. The tests cover the DFA, NFA, PDA and TM engines, regex parsing and equivalence, Earley membership, leftmost derivations, the grammar-to-PDA construction, the language rules against their definitions, ten practice questions per topic and every model answer, the answer checker, and the class standings.

## Project structure

The code is organised as vertical slices by feature. The formal machinery sits in a framework-free `Domain` layer.

```
Domain/                     Pure C#: no Blazor, no I/O
  Automata/                 Automaton model, DfaEngine, NfaEngine, PdaEngine, TuringEngine, MachineSchemaEngine, PatternMachines, DfaConversions
  Regular/                  RegexParser, EpsilonNfa (Thompson), Dfa (subset construction, product, minimization), Construction, StateElimination, LanguageComparer
  Grammars/                 ContextFreeGrammar, EarleyRecognizer, DerivationTracer, GrammarToPda, RegularGrammar
  Languages/                LanguageRule and RuleCompiler: languages defined by conditions
  Problems/                 SampleProblemLibrary (L1–L14), AnswerChecker, ReferenceAnswer
Features/
  Auth/                     Pages, AuthSession (AuthenticationStateProvider), Supabase and demo gateways
  Automata/                 Playground page, StateDiagram, TransitionGrid, ExecutionPanel, checkers, AnswerEditor, RuleEditor, LanguageBuilder, practice questions, library storage
  Classes/                  Class, question editor and question pages, PerformanceSummary, ClassStandings, classroom and classwork repositories
  Tutorials/                Tutorial pages, TutorialLibrary, LessonLibrary, lesson demos, TutorChat, GeminiClient, PromptGuard, ProblemVerifier
  Home/                     Landing, features and about pages
Shared/                     Layouts, nav bar, icons, toasts, browser storage, Supabase REST client
supabase/                   Migrations with row level security (schema, classes, class questions, activities)
tests/ProfAlan.Tests/       xUnit tests for the domain layer
```

Each slice keeps its own `Pages/`, `Components/`, `Services/` and `Models/` folders.

## Design

- One color scheme as tokens: white cards on a light gray surface, black ink, gray borders and muted text, and red for errors and highlights, with a matching dark palette. Accepted results stay green.
- Type: Cooper BT for display headings, Inter for UI text, Fira Code for alphabets, tuples, states and tapes. Cooper BT is a commercial font and is used when it is installed locally; otherwise headings fall back to Cooper Black, then Fraunces.
- All icons are inline SVG.

## Known limitations

- Class answers are marked by the teacher; the "Compare with the answer key" helper runs in the teacher's browser and never sets points by itself. Grammars, PDAs and Turing machines are compared on every string up to a length bound rather than proved equivalent.
- The Student/Instructor role is chosen at sign-up. A production deployment should approve instructors.

## Commit convention

Commits follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/): `feat(scope): …`, `fix(scope): …`, `refactor`, `test`, `docs`, `build` and `chore`.
