using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using KidsLearnMVC.DAL;
using KidsLearnMVC.Models;
using KidsLearnMVC.Models.ViewModels;
using KidsLearnMVC.Helpers;

namespace KidsLearnMVC.Controllers
{
    [RequireAdmin]
    public class AdminController : Controller
    {
        private KidsLearnContext db = new KidsLearnContext();

        // GET: Admin/Dashboard
        public ActionResult Dashboard()
        {
            // Statistics
            ViewBag.TotalUsers = db.Users.Count(u => u.IsActive);
            ViewBag.TotalChildren = db.Users.Count(u => u.UserType == "child" && u.IsActive);
            ViewBag.TotalParents = db.Users.Count(u => u.UserType == "parent" && u.IsActive);
            ViewBag.TotalAdmins = db.Users.Count(u => u.UserType == "admin" && u.IsActive);
            
            ViewBag.TotalGames = db.Games.Count(g => g.IsPublished);
            ViewBag.TotalCategories = db.Categories.Count(c => c.IsActive);
            ViewBag.TotalPlays = db.UserGameProgress.Sum(p => (int?)p.Plays) ?? 0;
            ViewBag.TotalQuizzes = db.Quizzes.Count(q => q.IsActive);

            // Recent activity
            ViewBag.RecentSessions = db.Sessions
                .Include(s => s.User)
                .OrderByDescending(s => s.LoginTime)
                .Take(10)
                .ToList();

            ViewBag.RecentRegistrations = db.Users
                .Where(u => u.IsActive)
                .OrderByDescending(u => u.CreatedAt)
                .Take(10)
                .ToList();

            // Top games
            ViewBag.TopGames = db.Games
                .Where(g => g.IsPublished)
                .OrderByDescending(g => g.Points)
                .Take(5)
                .ToList();

            return View();
        }

        #region Users Management
        
        // GET: Admin/Users
        public ActionResult Users(string search, string userType)
        {
            var query = db.Users.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.FirstName.Contains(search) || u.LastName.Contains(search) || u.Email.Contains(search) || (u.UsernameChild != null && u.UsernameChild.Contains(search)));
                ViewBag.Search = search;
            }

            if (!string.IsNullOrEmpty(userType))
            {
                query = query.Where(u => u.UserType == userType);
                ViewBag.UserType = userType;
            }

            var users = query.OrderByDescending(u => u.CreatedAt).ToList();
            return View(users);
        }

        // GET: Admin/UserDetails/5
        public ActionResult UserDetails(int id)
        {
            var user = db.Users.Find(id);
            if (user == null)
                return HttpNotFound();

            // Get user's stats
            var progress = db.UserGameProgress
                .Include(p => p.Game)
                .Where(p => p.UserId == id)
                .ToList();

            ViewBag.Progress = progress;

            var sessions = db.Sessions
                .Where(s => s.UserId == id)
                .OrderByDescending(s => s.LoginTime)
                .Take(10)
                .ToList();

            ViewBag.Sessions = sessions;

            var quizAttempts = db.QuizAttempts
                .Include(q => q.Quiz)
                .Where(q => q.UserId == id)
                .ToList();

            ViewBag.QuizAttempts = quizAttempts;

            return View(user);
        }

        // POST: Admin/ToggleUserStatus
        [HttpPost]
        public JsonResult ToggleUserStatus(int userId)
        {
            try
            {
                var user = db.Users.Find(userId);
                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                user.IsActive = !user.IsActive;
                db.SaveChanges();

                return Json(new { success = true, message = $"User {(user.IsActive ? "activated" : "deactivated")}", isActive = user.IsActive });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Admin/ResetPassword
        [HttpPost]
        public JsonResult ResetPassword(int userId, string newPassword)
        {
            try
            {
                var user = db.Users.Find(userId);
                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                if (string.IsNullOrWhiteSpace(newPassword))
                    return Json(new { success = false, message = "Password/PIN cannot be empty" });

                // Determine if this is a child (uses PIN) or parent/admin (uses Password)
                if (user.UserType == "child")
                {
                    // Reset PIN for children (typically 4-6 digits)
                    if (newPassword.Length < 4)
                        return Json(new { success = false, message = "PIN must be at least 4 digits" });
                    
                    user.Pin = PasswordHelper.HashPassword(newPassword);
                    db.SaveChanges();
                    return Json(new { success = true, message = "PIN reset successfully" });
                }
                else
                {
                    // Reset Password for parents/admins
                    if (newPassword.Length < 6)
                        return Json(new { success = false, message = "Password must be at least 6 characters" });
                    
                    user.Password = PasswordHelper.HashPassword(newPassword);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Password reset successfully" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Games Management

        // GET: Admin/Games
        public ActionResult Games()
        {
            var games = db.Games
                .Include(g => g.Category)
                .Include(g => g.CreatedBy)
                .OrderByDescending(g => g.CreatedAt)
                .ToList();

            return View(games);
        }

        // GET: Admin/CreateGame
        public ActionResult CreateGame()
        {
            ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
            return View();
        }

        // POST: Admin/CreateGame
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateGame(Game model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    model.CreatedByUserId = AuthHelper.GetUserId();
                    model.CreatedAt = DateTime.Now;
                    
                    db.Games.Add(model);
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Game created successfully!";
                    return RedirectToAction("Games");
                }

                ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error: " + ex.Message);
                ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
                return View(model);
            }
        }

        // GET: Admin/EditGame/5
        public ActionResult EditGame(int id)
        {
            var game = db.Games.Find(id);
            if (game == null)
                return HttpNotFound();

            ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
            return View(game);
        }

        // POST: Admin/EditGame/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditGame(Game model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var game = db.Games.Find(model.Id);
                    if (game == null)
                        return HttpNotFound();

                    game.Name = model.Name;
                    game.Type = model.Type;
                    game.CategoryId = model.CategoryId;
                    game.Points = model.Points;
                    game.Description = model.Description;
                    game.Instructions = model.Instructions;
                    game.Difficulty = model.Difficulty;
                    game.MinAge = model.MinAge;
                    game.MaxAge = model.MaxAge;
                    game.EstimatedMinutes = model.EstimatedMinutes;
                    game.IsPublished = model.IsPublished;

                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Game updated successfully!";
                    return RedirectToAction("Games");
                }

                ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error: " + ex.Message);
                ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();
                return View(model);
            }
        }

        // POST: Admin/DeleteGame/5
        [HttpPost]
        public JsonResult DeleteGame(int id)
        {
            try
            {
                var game = db.Games.Find(id);
                if (game == null)
                    return Json(new { success = false, message = "Game not found" });

                db.Games.Remove(game);
                db.SaveChanges();

                return Json(new { success = true, message = "Game deleted successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Cannot delete game: " + ex.Message });
            }
        }

        #endregion

        #region Categories Management

        // GET: Admin/Categories
        public ActionResult Categories()
        {
            var categories = db.Categories.OrderBy(c => c.Name).ToList();
            return View(categories);
        }

        // GET: Admin/CreateCategory
        public ActionResult CreateCategory()
        {
            return View();
        }

        // POST: Admin/CreateCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateCategory(Category model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    model.CreatedAt = DateTime.Now;
                    db.Categories.Add(model);
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Category created successfully!";
                    return RedirectToAction("Categories");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error: " + ex.Message);
                return View(model);
            }
        }

        // GET: Admin/EditCategory/5
        public ActionResult EditCategory(int id)
        {
            var category = db.Categories.Find(id);
            if (category == null)
                return HttpNotFound();

            return View(category);
        }

        // POST: Admin/EditCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditCategory(Category model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var category = db.Categories.Find(model.Id);
                    if (category == null)
                        return HttpNotFound();

                    category.Name = model.Name;
                    category.Description = model.Description;
                    category.IconClass = model.IconClass;
                    category.IsActive = model.IsActive;

                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Category updated successfully!";
                    return RedirectToAction("Categories");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error: " + ex.Message);
                return View(model);
            }
        }

        // GET: Admin/FixCategoryIcons
        public ActionResult FixCategoryIcons()
        {
            try
            {
                // Update existing categories with proper Font Awesome icon classes
                var categories = db.Categories.ToList();
                
                foreach (var category in categories)
                {
                    if (!string.IsNullOrEmpty(category.IconClass) && !category.IconClass.StartsWith("fas "))
                    {
                        // Add "fas " prefix if missing
                        if (category.IconClass.StartsWith("fa-"))
                        {
                            category.IconClass = "fas " + category.IconClass;
                        }
                    }
                    
                    // Set default icons if missing
                    if (string.IsNullOrEmpty(category.IconClass))
                    {
                        if (category.Name.ToLower().Contains("math"))
                            category.IconClass = "fas fa-calculator";
                        else if (category.Name.ToLower().Contains("word"))
                            category.IconClass = "fas fa-font";
                        else if (category.Name.ToLower().Contains("memory"))
                            category.IconClass = "fas fa-brain";
                        else if (category.Name.ToLower().Contains("logic"))
                            category.IconClass = "fas fa-puzzle-piece";
                        else
                            category.IconClass = "fas fa-gamepad";
                    }
                }
                
                db.SaveChanges();
                TempData["SuccessMessage"] = "Category icons have been fixed successfully!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error fixing icons: " + ex.Message;
            }
            
            return RedirectToAction("Categories");
        }

        #endregion

        #region Quizzes Management

        // GET: Admin/Quizzes
        public ActionResult Quizzes(int? gameId)
        {
            var query = db.Quizzes.Include(q => q.Game).AsQueryable();

            if (gameId.HasValue)
            {
                query = query.Where(q => q.GameId == gameId.Value);
                ViewBag.GameId = gameId;
                ViewBag.GameName = db.Games.Find(gameId.Value)?.Name;
            }

            var quizzes = query.OrderByDescending(q => q.CreatedAt).ToList();
            ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
            
            return View(quizzes);
        }

        // GET: Admin/CreateQuiz
        public ActionResult CreateQuiz(int? gameId)
        {
            ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
            
            if (gameId.HasValue)
            {
                ViewBag.SelectedGameId = gameId.Value;
            }

            return View();
        }

        // POST: Admin/CreateQuiz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateQuiz(Quiz model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    model.CreatedAt = DateTime.Now;
                    db.Quizzes.Add(model);
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Quiz created successfully!";
                    return RedirectToAction("Quizzes", new { gameId = model.GameId });
                }

                ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error: " + ex.Message);
                ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
                return View(model);
            }
        }

        // GET: Admin/EditQuiz/5
        public ActionResult EditQuiz(int id)
        {
            var quiz = db.Quizzes.Find(id);
            if (quiz == null)
                return HttpNotFound();

            ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
            return View(quiz);
        }

        // POST: Admin/EditQuiz/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditQuiz(Quiz model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var quiz = db.Quizzes.Find(model.Id);
                    if (quiz == null)
                        return HttpNotFound();

                    quiz.GameId = model.GameId;
                    quiz.Question = model.Question;
                    quiz.OptionA = model.OptionA;
                    quiz.OptionB = model.OptionB;
                    quiz.OptionC = model.OptionC;
                    quiz.OptionD = model.OptionD;
                    quiz.CorrectAnswer = model.CorrectAnswer;
                    quiz.Explanation = model.Explanation;
                    quiz.IsActive = model.IsActive;

                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Quiz updated successfully!";
                    return RedirectToAction("Quizzes", new { gameId = quiz.GameId });
                }

                ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error: " + ex.Message);
                ViewBag.Games = db.Games.Where(g => g.IsPublished).ToList();
                return View(model);
            }
        }

        // POST: Admin/DeleteQuiz/5
        [HttpPost]
        public JsonResult DeleteQuiz(int id)
        {
            try
            {
                var quiz = db.Quizzes.Find(id);
                if (quiz == null)
                    return Json(new { success = false, message = "Quiz not found" });

                db.Quizzes.Remove(quiz);
                db.SaveChanges();

                return Json(new { success = true, message = "Quiz deleted successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Cannot delete quiz: " + ex.Message });
            }
        }

        #endregion

        #region Statistics

        // GET: Admin/Statistics
        public ActionResult Statistics()
        {
            var stats = new StatisticsViewModel
            {
                TotalUsers = db.Users.Count(u => u.IsActive),
                Children = db.Users.Count(u => u.UserType == "child" && u.IsActive),
                Parents = db.Users.Count(u => u.UserType == "parent" && u.IsActive),
                Admins = db.Users.Count(u => u.UserType == "admin" && u.IsActive),
                
                TotalGames = db.Games.Count(),
                PublishedGames = db.Games.Count(g => g.IsPublished),
                TotalCategories = db.Categories.Count(c => c.IsActive),
                
                TotalPlays = db.UserGameProgress.Sum(p => (int?)p.Plays) ?? 0,
                TotalQuizAttempts = db.QuizAttempts.Count(),
                CorrectAnswers = db.QuizAttempts.Count(q => q.IsCorrect),
                
                TotalSessions = db.Sessions.Count(),
                TodaySessions = db.Sessions.Count(s => DbFunctions.TruncateTime(s.LoginTime) == DbFunctions.TruncateTime(DateTime.Now)),
                
                TotalFavorites = db.Favorites.Count(),
                TotalRatings = db.Ratings.Count(),
                AverageRating = db.Ratings.Any() ? db.Ratings.Average(r => (double?)r.Stars) ?? 0 : 0
            };

            ViewBag.Stats = stats;

            // Get daily stats for the last 7 days
            var sevenDaysAgo = DateTime.Now.AddDays(-7);
            var dailyStats = db.Sessions
                .Where(s => s.LoginTime >= sevenDaysAgo)
                .GroupBy(s => DbFunctions.TruncateTime(s.LoginTime))
                .Select(g => new DailyStatViewModel { Date = g.Key, Count = g.Count() })
                .OrderBy(x => x.Date)
                .ToList();

            ViewBag.DailyStats = dailyStats;

            // Top performers
            var topChildren = db.Users
                .Where(u => u.UserType == "child" && u.IsActive)
                .OrderByDescending(u => u.TotalPoints)
                .Take(10)
                .ToList();

            ViewBag.TopChildren = topChildren;

            return View();
        }

        #endregion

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

