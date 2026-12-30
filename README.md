# KidsLearn

An educational games platform for children, with separate areas for children, parents and administrators.

This is a university assignment, published for demonstration only. Do not deploy it as is: see [Security notice](#security-notice).

## Screenshots

The images show the ASP.NET MVC application.

| | |
|---|---|
| ![Child dashboard showing the Bronze Star level, progress to the next level, total points, streak and games played](docs/screenshots/child-dashboard.png)<br>Child dashboard with level, points and streak | ![Math Adventure game asking 6 * 6 with four answer buttons and counters for correct and wrong answers](docs/screenshots/math-game.png)<br>Math game with multiple-choice answers |
| ![Leaderboard page with the child's own rank, points and level above a table of top players](docs/screenshots/leaderboard.png)<br>Leaderboard with the child's own ranking | ![Admin page listing five games with type, category, difficulty, points and status, and buttons to edit or delete each one](docs/screenshots/admin-games.png)<br>Admin page for managing games |

## Two versions in this repository

| Version | Location | Status |
|---|---|---|
| ASP.NET MVC application | [`KidsLearnMVC/`](KidsLearnMVC) | Full application: server code, database model and pages |
| Earlier front end | Repository root (`index.html`, `app.js`, `styles.css`) | Front end only. It calls a backend under `api/` that is not included, so login, games, quizzes and dashboards do not work from this code alone |

The two versions are independent. The MVC application does not use the files in the root.

## ASP.NET MVC application

### Features

**Everyone**
- Browse published games with search, category and difficulty filters, and sorting
- View the details of a game and related games in the same category
- Rate a game from one to five stars and leave a comment, once signed in
- Register as a child or a parent, and log in; adults use an email and password, children use a username and PIN

**Child**
- Play three types of game in the browser: math, word and memory
- Answer multiple-choice quizzes and see the correct answer with an explanation
- Earn points and move through six named levels, with 100 points between levels
- Save favorite games and find played and favorite games under My Games
- See personal progress for each game and a leaderboard of the top 20 children

**Parent**
- Create child accounts for ages 5 to 12
- See the linked children on a dashboard with their combined points and games played
- Review a child's game progress, quiz attempts, favorites and recent logins
- See recent activity across all linked children
- Deactivate a child account

Children are linked to a parent through the parent's email address.

**Admin**
- Search and filter users, view their details, activate or deactivate accounts, and reset passwords and PINs
- Create, edit, publish and delete games
- Create and edit categories
- Create, edit and delete quiz questions
- View statistics on users, games, quiz attempts and logins, including daily logins for the last seven days

### Tech stack

- C# on .NET Framework 4.8
- ASP.NET MVC 5.2.9 with Razor views
- Entity Framework 6.4.4 (Code First)
- SQL Server LocalDB
- JavaScript with jQuery 3.7.1, and custom CSS
- Font Awesome, Google Fonts and jQuery are loaded from public CDNs, so the pages need an internet connection to display correctly

### Folder structure

```
KidsLearnMVC/
  App_Start/       Route configuration
  Content/css/     Style sheets
  Controllers/     Home, Account, Child, Parent and Admin controllers
  DAL/             Entity Framework context and the initial data
  Helpers/         Session login, role checks, password hashing and levels
  Models/          Database entities, with view models in ViewModels/
  Properties/      Assembly information
  Scripts/app/     Shared JavaScript
  Views/           Razor pages, one folder for each controller
  Global.asax      Application start-up
  Web.config       Configuration and the database connection string
  KidsLearnMVC.sln Visual Studio solution
```

### Run it in Visual Studio

Requirements: Windows and Visual Studio 2022 with the **ASP.NET and web development** workload, the .NET Framework 4.8 targeting pack and SQL Server Express LocalDB.

1. Clone the repository:

   ```
   git clone https://github.com/Saidknk/kidslearn-platform.git
   ```

2. Open `KidsLearnMVC/KidsLearnMVC.sln` in Visual Studio.
3. Right-click the solution and select **Restore NuGet Packages**.
4. To get an admin account, set these two environment variables before the first run, then restart Visual Studio so that it picks them up:

   | Variable | Value |
   |---|---|
   | `KIDSLEARN_ADMIN_EMAIL` | Email address of the admin account |
   | `KIDSLEARN_ADMIN_PASSWORD` | Password of the admin account |

   In Windows, use **Edit environment variables for your account**. Choose your own password and do not commit it.
5. Build the solution and press **F5** to start it with IIS Express.

On first use, Entity Framework creates a database named `KidsLearnMVC` on `(LocalDB)\MSSQLLocalDB` and adds four categories, five games and sample quiz questions. It also adds the admin account if both variables are set; if one is missing, everything else is created without an admin.

The variables are read only when the database is created. A database made by an earlier version keeps its old admin account with the published password, so delete that database and let the application create it again. This also deletes all accounts and progress stored in it.

To use another SQL Server instance, change the `KidsLearnContext` connection string in `KidsLearnMVC/Web.config`.

### Security notice

This application is for demonstration only and should not be deployed as is:

- Passwords and PINs are stored with PBKDF2 (SHA-256, 600,000 iterations, a random salt for each value). Accounts from an earlier version keep their old unsalted SHA-256 hash until the next successful login.
- PINs can have as few as four digits and login attempts are not limited, so a PIN can still be guessed.
- The games run in the browser and the quiz page contains the correct answers. The server refuses impossible game results and gives points for each quiz question only once, but a child can still send a believable false result.
- Debug mode is on and custom error pages are off in `Web.config`.

Public registration creates child and parent accounts only. The admin account comes from the two environment variables described above. Earlier commits contain an admin code and an admin password that are no longer used. Both are public, so do not reuse them anywhere.

## Earlier front end

The files in the repository root are an earlier version written in plain HTML, CSS and JavaScript, with [Chart.js](https://www.chartjs.org/) for the admin charts.

| File | Purpose |
|---|---|
| `index.html` | All the pages |
| `styles.css` | Styles |
| `app.js` | Games, quizzes, points, dashboards and API calls |

To view the interface, run this in the repository root and open <http://localhost:8000>:

```
python -m http.server 8000
```

Known gaps:

- The backend under `api/` is not included.
- The sound files that `app.js` loads from `/kidslearn/assets/sfx/` are missing.
