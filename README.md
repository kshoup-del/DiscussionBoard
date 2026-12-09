# Discussion Board Starter Project

This repository provides the starter project for the **Discussion Board** ASP.NET Core assignment.

You will fork this repository into your own GitHub account and use your fork throughout the project. Your Git repository will serve as the working history of your project and will also be used to create the ZIP file you submit to Blackboard.

> **Important:** Do not download the repository as a ZIP file to begin the assignment. Fork the repository on GitHub and then clone your fork as described below.

## Current Project Status

| Lesson | Status |
| --- | --- |
| Starter Project | ![Starter Project Tests](../../actions/workflows/starter-tests.yml/badge.svg) |
| Database Integration and Initial UI | ![Database and UI Tests](../../actions/workflows/database-ui.yml/badge.svg) |

Each badge shows the current status of the automated tests for that stage of the project. A new lesson's badge should initially be failing; it should become green as you complete that lesson's requirements.

## Project Environment

- .NET 10
- Rider-friendly repository
- Shared MSBuild settings in `Directory.Build.props`
- Local .NET tools in `.config/dotnet-tools.json`
- xUnit.net v3-generation tests using the 4.x package line and Microsoft Testing Platform v2
- SQLite development databases are generated state and are not committed

# Fork and Clone the Starter Repository

## Fork the Repository

Open the starter repository on GitHub and select **Fork** in the upper-right corner of the repository page.

This creates your own copy of the repository under your GitHub account.

You will make your changes in **your fork**, not in the original class repository.

## Clone Your Fork

On the GitHub page for **your fork**, select **Code → SSH** and copy the SSH repository address.

In a command-line terminal such as Git Bash, change to the directory where you keep your class projects with the cd command:

In Git Bash:
```bash
cd ~/RiderProjects/
```

In Windows Terminal:
```bash
cd $env:USERPROFILE\RiderProjects
```

In cmd.exe:
```bash
cd %USERPROFILE%\RiderProjects
```

Then run:

```bash
git clone <your-repository-address>
```

For example:

```bash
git clone git@github.com:yourusername/DiscussionBoard.git
```

Then enter the repository directory:

```bash
cd <repository directory>
```

## Verify Your Repository

Run:

```bash
git status
```

You should see a message similar to:

```text
On branch main
Your branch is up to date with 'origin/main'.

nothing to commit, working tree clean
```

Next, check which GitHub repository your local project is connected to:

```bash
git remote -v
```

The `origin` addresses should point to your GitHub fork. For example:

```text
origin  git@github.com:yourusername/DiscussionBoard.git (fetch)
origin  git@github.com:yourusername/DiscussionBoard.git (push)
```

## Add the Instructor Repository

Your fork is called `origin` locally and points to your repository on GitHub. You will also add the instructor's starter repository as a second remote called `upstream`.

You only need to do this once:

```bash
git remote add upstream git@github.com:WVUP/DiscussionBoard.git
```

Verify the configuration:

```bash
git remote -v
```

You should now see both `origin` and `upstream`.

---

# Open and Verify the Starter Project

Open `DiscussionBoard.slnx` in JetBrains Rider.

Allow Rider to restore the project's NuGet packages if necessary.

Before changing any code, verify that the starter project builds successfully.

From Rider, use **Build → Build Solution**.

You can also build from a terminal in the repository root:

```bash
dotnet build
```

Then run the automated tests:

```bash
dotnet test
```

Finally, run the ASP.NET Core application from Rider and verify that it opens successfully in your browser.

Do not begin the assignment until the starter project builds, the tests run, and the application starts successfully.

# Working with GitHub

Check your repository on GitHub and make sure your recent commits appear there in your main branch.

A good rule for this class is:

> **Pull when you begin. Commit while you work. Push before you leave.**

---

# Receiving Lesson Updates

New lesson requirements, automated tests, GitHub Actions workflows, and README updates are released through the course updater.

The updater receives instructor materials from `upstream` while leaving your normal `origin` workflow unchanged.

## Install the Next Lesson

Before installing a lesson update, make sure your current work is committed in git:

```bash
git status
```

Your working tree should be clean.

Then run:

```bash
dotnet run --project tools/CourseUpdater
```

The updater will:

1. Verify that your working tree is clean.
2. Fetch the available instructor lesson releases.
3. Determine the next lesson you need.
4. Install that lesson's tests, GitHub Actions workflow, README changes, and other instructor-provided files.

After the update is installed, run:

```bash
dotnet clean
dotnet restore
dotnet build
dotnet test
```

A newly released lesson may contain tests that fail at first. **This is expected.** Those tests describe behavior you will implement during the lesson.

Push the installed lesson update to your GitHub fork:

```bash
git push
```

## Check Lesson Status

To see which lesson updates have already been installed:

```bash
dotnet run --project tools/CourseUpdater -- --list
```

If the updater cannot install a lesson automatically, it will return the repository to its previous state. Run:

```bash
git status
```

and ask for assistance before trying to force the update.

# Before Submitting

Before creating your submission, make sure the project is in a working state.

Run:

```bash
dotnet build
```

Then:

```bash
dotnet test
```

Make sure all tests are passing.

Run the application and verify its behavior in your browser.

Next, check Git:

```bash
git status
```

You should see:

```text
nothing to commit, working tree clean
```

If you have changes that should be part of your assignment, commit them before continuing.

Finally:

```bash
git push
```

Verify on GitHub that your most recent commit appears in your repository and that all badges in your README are green.

---

# Submitting the Project to Blackboard

Your Blackboard submission should contain the **committed version** of your Git project.

From the root directory of the repository, run:

```bash
git archive HEAD -o <yourname>-DiscussionBoard.zip
```

For example:

```bash
git archive HEAD -o JaneSmith-DiscussionBoard.zip
```

This creates a ZIP archive from the most recent Git commit.

Because the archive is created by Git, files that are not tracked by the repository—such as build output and IDE-specific files—will not be included.

> **Important:** `git archive` includes only committed files. If you forgot to commit a change, that change will **not** be included in your submission.

After creating the archive, open the ZIP file and verify that it contains:

```text
src/
tests/
tools/
.course/
DiscussionBoard.slnx
global.json
README.md
```

Submit the resulting ZIP file to Blackboard along with the URL of your project's GitHub repository.

---

# Git Command Quick Reference

| Command | Purpose |
| --- | --- |
| `git status` | See the current state of your repository |
| `git diff` | See your uncommitted changes |
| `git pull` | Get changes from your GitHub fork |
| `git add .` | Stage your changes for a commit |
| `git commit -m "message"` | Create a checkpoint |
| `git push` | Send your commits to GitHub |
| `git log --oneline` | View your commit history |
| `dotnet run --project tools/CourseUpdater` | Install the next lesson update |
| `dotnet run --project tools/CourseUpdater -- --list` | Show installed lesson updates |
| `git restore <file>` | Discard uncommitted changes to a file |

## The Workflow to Remember

```text
START WORK
    ↓
git status
    ↓
git pull
    ↓
Make a small set of changes
    ↓
Build and test
    ↓
git add .
    ↓
git commit
    ↓
Continue working
    ↓
git push
    ↓
CHECK GITHUB
```

**Pull when you begin. Commit while you work. Push before you leave

Features
- Forums and discussions. Signed-in users can create discussions and reply to individual posts. Replies appear beneath their parent post.
- User profiles. Users can choose a display name and avatar. Both appear alongside their discussions and replies.
- Discussion and post voting. Signed-in users can upvote or downvote a discussion or post, switch their vote, or select the same vote again to remove it. The controls show separate upvote and downvote counts and the user’s current selection. Database constraints enforce one active vote per user per item.
- Rich-text editing. Discussion and reply editors support bold, italic, lists, and links. The server sanitizes formatted content and allows HTTP and HTTPS links.

Dependencies and database requirements
-DiscussionBoard uses ASP.NET Core Razor Pages on .NET 10, ASP.NET Core Identity for accounts and roles, Entity Framework Core with SQLite for storage, HtmlSanitizer for rich text, and Serilog for structured logs.
-For local development, install a stable .NET 10 SDK compatible with global.json. The repository includes a local tool manifest for dotnet-ef 10.0.12. Container deployment requires Docker Desktop running Linux containers with Docker Compose.
-SQLite stores the database in a single file and runs without a separate database server. The application needs write access to the database directory and the Logs directory.

Configuration
-ConnectionStrings:DefaultConnection -	Uses DataSource=Data/discussion.db locally and Data Source=/app/Data/discussion.db in the container.
-AdminAccount__Email -	Email address used to create the initial administrator in Production.
-AdminAccount__Password -	Password used when creating that administrator. Changing this value later does not reset an existing account’s password.
-KnownProxy -	Trusted Nginx address for forwarded headers. The default, 172.30.50.10, matches the static address in compose.yaml.

Libraries Used
Library
ASP.NET Core Razor Pages -	Renders forum, discussion, and profile pages and handles form submissions.
ASP.NET Core Identity -	Handles registration, sign-in, and role management.
Entity Framework Core with SQLite -	Stores accounts, discussions, posts, profiles, and votes. Migrations create and update the database schema.
Quill -	Provides the rich-text editor for discussions and replies, with toolbar controls for bold, italic, lists, and links.
HtmlSanitizer -	Sanitizes rich-text content on the server and preserves supported formatting.
AngleSharp -	Parses sanitized HTML so the application can validate link destinations and extract plain text for previews.
Bootstrap Icons -	Provides the thumbs-up and thumbs-down icons for discussion and post voting.
Serilog	- Writes structured application logs to the console and daily JSON files.
xUnit.net -	Runs automated tests for features including voting, profile display, and nested replies.

Deployment with Docker Compose
Validate the configuration, build the application, and start the services:
docker compose config --quiet
docker compose up -d --build

docker compose ps -a
docker compose logs discussionboard

The volume-init service should exit with code 0. The discussionboard and nginx services should be running, and the application logs should show Database migrations applied. Open http://localhost and sign in with the administrator credentials from .env. Nginx serves the site on local port 80.

o stop the deployment, run docker compose down. The discussionboard-data and discussionboard-logs volumes preserve the SQLite database and application logs between deployments. Run docker compose up -d to start the site again. Using docker compose down -v deletes both volumes and their contents.
