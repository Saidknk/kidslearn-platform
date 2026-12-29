# KidsLearn

An interactive learning platform for children, with separate dashboards for children, parents and admins. This repository holds the front end, written in plain HTML, CSS and JavaScript.

> **Status:** front end only. The page calls a backend API under `api/` that is not in this repository, so login and everything behind it (games, quizzes, points and dashboards) do not work from this code alone.

## Features

**Children**
- Three games: Math Adventure, Word Challenge and Memory Match
- Short math and science quizzes
- Points, streaks, 10 levels with badges, and a leaderboard

**Parents**
- Add child accounts that log in with a username and PIN
- Follow each child's progress

**Admins**
- User, login and game reports, with charts
- Add and remove games
- Ban or unban accounts and end sessions

## Built with

- HTML, CSS and JavaScript, with no framework
- [Chart.js](https://www.chartjs.org/) for the admin charts

## Run it locally

```
git clone https://github.com/Saidknk/kidslearn-platform.git
cd kidslearn-platform
python -m http.server 8000
```

Open <http://localhost:8000> to see the interface.

## Files

| File | Purpose |
|---|---|
| `index.html` | All the pages |
| `styles.css` | Styles |
| `app.js` | Games, quizzes, points, dashboards and API calls |

## Known gaps

- The backend is not included.
- The sound files that `app.js` loads from `/kidslearn/assets/sfx/` are missing.
