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
            }

            return View(game);
        }

        // POST: Child/UpdateProgress
        [HttpPost]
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

                bool isCorrect = quiz.CorrectAnswer.Equals(answer, StringComparison.OrdinalIgnoreCase);

                // Record attempt
                var attempt = new QuizAttempt
                {
                    UserId = userId.Value,
                    QuizId = quizId,
                    UserAnswer = answer.ToUpper(),
                    IsCorrect = isCorrect,
                    AttemptedAt = DateTime.Now
                };
                db.QuizAttempts.Add(attempt);

                // If correct, award points
                if (isCorrect)
                {
                    var user = db.Users.Find(userId.Value);
                    user.TotalPoints += quiz.Game.Points;
                    user.Level = (user.TotalPoints / 100) + 1;
                }

                db.SaveChanges();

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

