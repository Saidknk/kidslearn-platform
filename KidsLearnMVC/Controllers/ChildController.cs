using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using KidsLearnMVC.DAL;
using KidsLearnMVC.Models;
using KidsLearnMVC.Helpers;

namespace KidsLearnMVC.Controllers
{
    [RequireChild]
    public class ChildController : Controller
    {
        // Limits of the games in Views/Child/PlayGame.cshtml
        private const int MathQuestions = 10;
        private const int WordQuestions = 10;
        private const int MemoryPairs = 8;

        // Allowed difference between the browser's clock and the server's clock
        private const int ClockToleranceSeconds = 2;

        private KidsLearnContext db = new KidsLearnContext();

        // GET: Child/Dashboard
        public ActionResult Dashboard()
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var user = db.Users.Find(userId.Value);
            if (user == null)
                return HttpNotFound();

            // Get user's game progress
            var progress = db.UserGameProgress
                .Include(p => p.Game)
                .Where(p => p.UserId == userId.Value)
                .OrderByDescending(p => p.LastPlayed)
                .Take(5)
                .ToList();

            ViewBag.Progress = progress;
            ViewBag.TotalGamesPlayed = user.GamesPlayed;
            ViewBag.TotalPoints = user.TotalPoints;
            ViewBag.CurrentLevel = user.Level;
            ViewBag.CurrentStreak = user.Streak;

            // Get favorites
            var favorites = db.Favorites
                .Include(f => f.Game)
                .Where(f => f.UserId == userId.Value)
                .OrderByDescending(f => f.CreatedAt)
                .Take(6)
                .ToList();

            ViewBag.Favorites = favorites;

            // Get recent achievements/quiz attempts
            var recentQuizzes = db.QuizAttempts
                .Include(q => q.Quiz)
                .Include(q => q.Quiz.Game)
                .Where(q => q.UserId == userId.Value)
                .OrderByDescending(q => q.AttemptedAt)
                .Take(5)
                .ToList();

            ViewBag.RecentQuizzes = recentQuizzes;

            return View(user);
        }

        // GET: Child/Games (My Games - Personalized for the logged-in child)
        public ActionResult Games(string type, string difficulty)
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var user = db.Users.Find(userId.Value);
            if (user == null)
                return HttpNotFound();

            // Get games the child has played
            var playedGameIds = db.UserGameProgress
                .Where(p => p.UserId == userId.Value)
                .Select(p => p.GameId)
                .ToList();

            // Get favorite game IDs
            var favoriteGameIds = db.Favorites
                .Where(f => f.UserId == userId.Value)
                .Select(f => f.GameId)
                .ToList();

            // ONLY show played and favorite games (no recommendations!)
            var myGameIds = playedGameIds.Union(favoriteGameIds).ToList();

            // Build query for MY games - ONLY if there are any
            IQueryable<Game> query;
            
            if (myGameIds.Any())
            {
                query = db.Games
                    .Include(g => g.Category)
                    .Where(g => myGameIds.Contains(g.Id) && g.IsPublished);
            }
            else
            {
                // Return empty query if no games played or favorited
                query = db.Games
                    .Include(g => g.Category)
                    .Where(g => false); // Returns empty list
            }

            // Type filter
            if (!string.IsNullOrEmpty(type))
            {
                query = query.Where(g => g.Type == type);
                ViewBag.Type = type;
            }

            // Difficulty filter
            if (!string.IsNullOrEmpty(difficulty))
            {
                query = query.Where(g => g.Difficulty == difficulty);
                ViewBag.Difficulty = difficulty;
            }

            var games = query.OrderByDescending(g => favoriteGameIds.Contains(g.Id))
                            .ThenByDescending(g => playedGameIds.Contains(g.Id))
                            .ThenBy(g => g.Name)
                            .ToList();

            // Pass additional data to view
            ViewBag.PlayedGameIds = playedGameIds;
            ViewBag.FavoriteGameIds = favoriteGameIds;
            ViewBag.TotalPlayedGames = playedGameIds.Count;
            ViewBag.TotalFavorites = favoriteGameIds.Count;

            return View(games);
        }

        // GET: Child/PlayGame/5
        public ActionResult PlayGame(int id)
        {
            var game = db.Games
                .Include(g => g.Category)
                .FirstOrDefault(g => g.Id == id && g.IsPublished);

            if (game == null)
                return HttpNotFound();

            var userId = AuthHelper.GetUserId();
            if (userId.HasValue)
            {
                // Get or create progress record
                var progress = db.UserGameProgress.FirstOrDefault(p => p.UserId == userId.Value && p.GameId == id);
                ViewBag.Progress = progress;

                // UpdateProgress compares the reported time with this
                if (Session[GameStartKey(id)] == null)
                    Session[GameStartKey(id)] = DateTime.UtcNow;
            }

            return View(game);
        }

        private static string GameStartKey(int gameId)
        {
            return "GameStart_" + gameId;
        }

        /// <summary>
        /// Highest number of correct answers in one game.
        /// Chooses the game in the same order as initializeGameContent() in PlayGame.cshtml.
        /// </summary>
        private static int GetMaxCorrect(Game game)
        {
            string type = (game.Type ?? "").ToLowerInvariant();
            string name = (game.Name ?? "").ToLowerInvariant();

            if (type.Contains("math") || name.Contains("math"))
                return MathQuestions;
            if (type.Contains("memory") || name.Contains("memory"))
                return MemoryPairs;
            if (type.Contains("word") || name.Contains("word") || name.Contains("spell"))
                return WordQuestions;

            return MathQuestions;
        }

        /// <summary>
        /// Check a result sent by the browser. Returns an error message, or null when it is possible.
        /// </summary>
        private string ValidateGameResult(Game game, int correct, int wrong, int timeSeconds)
        {
            if (correct < 0 || wrong < 0 || timeSeconds < 0)
                return "Invalid game result";

            if (correct > GetMaxCorrect(game))
                return "Too many correct answers for this game";

            // The games wait between answers, so one second per answer after the first is a safe minimum
            if (timeSeconds < (long)correct + wrong - 1)
                return "The game time is too short";

            // A game cannot last longer than the time since the page was opened or the last result was saved
            var start = Session[GameStartKey(game.Id)] as DateTime?;
            if (!start.HasValue)
                return "Please open the game page again";
            if (timeSeconds > (DateTime.UtcNow - start.Value).TotalSeconds + ClockToleranceSeconds)
                return "The game time is too long";

            return null;
        }

        // POST: Child/UpdateProgress
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateProgress(int gameId, int correct, int wrong, int timeSeconds)
        {
            try
            {
                var userId = AuthHelper.GetUserId();
                if (!userId.HasValue)
                    return Json(new { success = false, message = "Not authenticated" });

                var user = db.Users.Find(userId.Value);
                var game = db.Games.Find(gameId);

                if (user == null || game == null)
                    return Json(new { success = false, message = "User or game not found" });

                string error = ValidateGameResult(game, correct, wrong, timeSeconds);
                if (error != null)
                    return Json(new { success = false, message = error });

                // Get or create progress
                var progress = db.UserGameProgress.FirstOrDefault(p => p.UserId == userId.Value && p.GameId == gameId);
                
                if (progress == null)
                {
                    progress = new UserGameProgress
                    {
                        UserId = userId.Value,
                        GameId = gameId,
                        Plays = 0,
                        Correct = 0,
                        Wrong = 0,
                        BestStreak = 0,
                        TotalSeconds = 0,
                        CreatedAt = DateTime.Now
                    };
                    db.UserGameProgress.Add(progress);
                }

                // Update progress
                progress.Plays++;
                progress.Correct += correct;
                progress.Wrong += wrong;
                progress.TotalSeconds += timeSeconds;
                progress.LastPlayed = DateTime.Now;

                // Calculate progress percentage
                int totalQuestions = correct + wrong;
                if (totalQuestions > 0)
                {
                    progress.ProgressPercent = (byte)((correct * 100) / totalQuestions);
                }

                // Update best streak
                if (correct > progress.BestStreak)
                {
                    progress.BestStreak = correct;
                }

                // Update user stats
                user.GamesPlayed++;
                user.TotalPoints += game.Points * correct;
                user.Streak = correct;

                // Level up logic (every 100 points)
                user.Level = (user.TotalPoints / 100) + 1;

                // Game stats are tracked through UserGameProgresses instead

                db.SaveChanges();

                // The next result for this game must fit in the time from now on
                Session[GameStartKey(gameId)] = DateTime.UtcNow;

                return Json(new { 
                    success = true, 
                    message = "Progress saved!",
                    newTotalPoints = user.TotalPoints,
                    newLevel = user.Level,
                    pointsEarned = game.Points * correct
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Child/Quiz/5
        public ActionResult Quiz(int id)
        {
            var game = db.Games.Find(id);
            if (game == null)
                return HttpNotFound();

            var quizzes = db.Quizzes
                .Where(q => q.GameId == id && q.IsActive)
                .ToList();

            if (!quizzes.Any())
            {
                TempData["ErrorMessage"] = "No quizzes available for this game yet.";
                return RedirectToAction("PlayGame", new { id = id });
            }

            ViewBag.Game = game;
            return View(quizzes);
        }

        // POST: Child/SubmitQuiz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SubmitQuiz(int quizId, string answer)
        {
            try
            {
                var userId = AuthHelper.GetUserId();
                if (!userId.HasValue)
                    return Json(new { success = false, message = "Not authenticated" });

                var quiz = db.Quizzes.Include(q => q.Game).FirstOrDefault(q => q.Id == quizId);
                if (quiz == null)
                    return Json(new { success = false, message = "Quiz not found" });

                string userAnswer = (answer ?? "").Trim().ToUpperInvariant();
                if (userAnswer.Length != 1 || !"ABCD".Contains(userAnswer))
                    return Json(new { success = false, message = "Please choose an answer" });

                bool isCorrect = quiz.CorrectAnswer.Equals(userAnswer, StringComparison.OrdinalIgnoreCase);

                using (var transaction = db.Database.BeginTransaction())
                {
                    // Lock the user's row, so that two requests at the same time cannot both earn the points
                    var user = db.Users
                        .SqlQuery("SELECT * FROM Users WITH (UPDLOCK, ROWLOCK) WHERE Id = @p0", userId.Value)
                        .FirstOrDefault();
                    if (user == null)
                        return Json(new { success = false, message = "User not found" });

                    bool alreadyCorrect = db.QuizAttempts
                        .Any(a => a.UserId == userId.Value && a.QuizId == quizId && a.IsCorrect);

                    // Record attempt
                    var attempt = new QuizAttempt
                    {
                        UserId = userId.Value,
                        QuizId = quizId,
                        UserAnswer = userAnswer,
                        IsCorrect = isCorrect,
                        AttemptedAt = DateTime.Now
                    };
                    db.QuizAttempts.Add(attempt);

                    // Award points only for the first correct answer to this question
                    if (isCorrect && !alreadyCorrect)
                    {
                        user.TotalPoints += quiz.Game.Points;
                        user.Level = (user.TotalPoints / 100) + 1;
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }

                return Json(new { 
                    success = true, 
                    isCorrect = isCorrect,
                    correctAnswer = quiz.CorrectAnswer,
                    explanation = quiz.Explanation
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Child/Progress
        public ActionResult Progress()
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var allProgress = db.UserGameProgress
                .Include(p => p.Game)
                .Include(p => p.Game.Category)
                .Where(p => p.UserId == userId.Value)
                .OrderByDescending(p => p.LastPlayed)
                .ToList();

            return View(allProgress);
        }

        // GET: Child/Leaderboard
        public ActionResult Leaderboard()
        {
            var topPlayers = db.Users
                .Where(u => u.UserType == "child" && u.IsActive)
                .OrderByDescending(u => u.TotalPoints)
                .ThenByDescending(u => u.Level)
                .Take(20)
                .ToList();

            var userId = AuthHelper.GetUserId();
            if (userId.HasValue)
            {
                var currentUser = db.Users.Find(userId.Value);
                ViewBag.CurrentUser = currentUser;
                
                // Find user's rank
                var allUsers = db.Users
                    .Where(u => u.UserType == "child" && u.IsActive)
                    .OrderByDescending(u => u.TotalPoints)
                    .ToList();
                
                ViewBag.UserRank = allUsers.FindIndex(u => u.Id == userId.Value) + 1;
            }

            return View(topPlayers);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

