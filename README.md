<div align="center">

# ProfAlan

***Watch automata think.***

**ProfAlan is a hands-on studio for automata theory.** Draw a machine, feed it a string, and watch it decide, one step at a time.

[**Try it live →**](https://profalan.vercel.app)

<img src="docs/images/hero.gif" alt="A DFA for strings ending in bb reading its input one symbol at a time" width="640" />

</div>

---

## Why ProfAlan?

Automata theory is usually learned on paper: you draw a machine, trace a string by hand, and hope you got it right. ProfAlan makes the machine **move**. Every state lights up as it is reached, every symbol is crossed off as it is read, and the answer, accepted or rejected, appears the moment the input runs out.

The lessons and practice questions are based on Lewis & Papadimitriou's *Elements of the Theory of Computation*.

## A look inside

### Draw it, then press Play

The Playground is where machines are built. Add states, connect them with arrows, and ProfAlan writes out the formal definition beside your drawing. Then press **Play**, type a string, and follow along.

It works for **DFAs, NFAs, pushdown automata and Turing machines**, as well as **context-free grammars** and **regular expressions**.

### Learn one topic at a time

The Tutorials walk through each topic with a short explanation, an animated illustration, worked examples and a quick check at the end. Stuck? The **Ask ProfAlan** chat button in the corner answers questions about the lesson, using your own free Gemini API key from Google AI Studio. The key is kept in your browser only.

### Practise until it clicks

There are **140 practice questions**, ten for each of the fourteen topics, from beginner to advanced. Build your answer and ProfAlan checks it right away.

### Describe a language, get the machines

Type something like *"starts with aa and ends with bb"* into the Language Builder, and ProfAlan gives you the regular expression, DFA, NFA, grammar, PDA and Turing machine for it, plus the shortest strings that are in and out of the language.

### Classes

Teachers create a class and share its code. Inside, they post **activities**, add questions to each one under a topic, and check every answer with points and feedback. Students join with the code, answer, and see their marks come back.

## Walkthrough

### As a student

1. Sign up as a Student and open **Tutorials**. Pick a topic and read through it.
2. Head to the **Playground** and draw a machine: add states, connect them, and mark the start and final states.
3. Press **Play**, enter a string, and watch it run.
4. Open **Practice Questions**, choose a question, build your answer and press **Check answer**.
5. Join your teacher's class from **Classes** with the code they gave you, then answer the activity's questions.

### As a teacher

1. Sign up as an Instructor and create a class in **Classes**. Share its code.
2. Press **New activity** to make a quiz or a lab, and set a deadline if it has one.
3. In the activity, press **Add question**, write the question, choose its topic and points, and publish it.
4. Check answers under **To check**: mark them correct or incorrect and give points.
5. See how the whole class is doing under **Performance**.

## Run it on your computer

You need:

- the [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org) 20 or newer, for the Tailwind CSS build

```bash
git clone https://github.com/sjq-158/ProfAlan.git
cd ProfAlan
dotnet watch
```

Open **<http://localhost:5039>**. `dotnet watch` reloads the page whenever you save a file.

Every build also does the following for you:

1. Runs `npm install` the first time, to get the Tailwind CSS command-line tool.
2. Writes `wwwroot/appsettings.json` from your `.env` file.
3. Builds the styles from `Styles/app.css` into `wwwroot/css/app.css`. That file is generated, so it is not in the repository.

`dotnet watch` does not rebuild the styles when you only change a Tailwind class in a `.razor` file. To see those changes right away, run this in a second terminal:

```bash
npm run css:watch
```

### Demo mode or your own Supabase project

With no `.env` file, ProfAlan runs in **demo mode**: accounts, saved machines and classes are kept in your browser's local storage.

To use a Supabase database instead:

1. Copy `.env.example` to `.env`.
2. Fill in `SUPABASE_URL` and `SUPABASE_ANON_KEY` from your Supabase project's API settings.
3. Run the SQL files in `supabase/migrations` on your project, oldest first.
4. Run `dotnet watch` again.

### Run the tests

```bash
dotnet test tests/ProfAlan.Tests
```

## Project structure

```text
ProfAlan/
├── Domain/                 The automata theory itself, with no UI
│   ├── Automata/           DFA, NFA, PDA and Turing machine engines
│   ├── Grammars/           Context-free and regular grammars
│   ├── Languages/          Turning a description into a language
│   ├── Problems/           The 140 practice questions and answer checking
│   └── Regular/            Regular expressions and conversions between them
├── Features/               The pages, one folder per part of the site
│   ├── Auth/               Sign up, sign in and password reset
│   ├── Automata/           The Playground and its diagram editor
│   ├── Classes/            Classes, activities, questions and answers
│   ├── Home/               Landing, Features and About pages
│   └── Tutorials/          Lessons, quick checks and the Ask ProfAlan chat
├── Shared/                 Layout and common components
├── Styles/                 The Tailwind source stylesheet (app.css)
├── wwwroot/                Static files served to the browser
├── supabase/migrations/    The database tables and access rules
├── scripts/                Build helpers (settings file and Vercel build)
├── tests/ProfAlan.Tests/   Unit tests
└── docs/images/            The animation in this README
```

## Built with

Blazor WebAssembly on .NET 10 · Tailwind CSS 4 · Supabase · hosted on Vercel

## Made by

**Ericka Fatima Reign R. Ligaray** for Applications Development and Emerging Technologies (CSIT321), Cebu Institute of Technology – University.
