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
    [RequireParent]
    public class ParentController : Controller
    {
        private KidsLearnContext db = new KidsLearnContext();

        // GET: Parent/Dashboard
        public ActionResult Dashboard()
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var user = db.Users.Find(userId.Value);
            if (user == null)
                return HttpNotFound();

            // Get children linked to this parent
            var children = db.Users
                .Where(u => u.ParentEmail == user.Email && u.UserType == "child" && u.IsActive)
                .OrderBy(u => u.FirstName)
                .ToList();

            ViewBag.Children = children;
            ViewBag.TotalChildren = children.Count;

            // Calculate total stats across all children
            ViewBag.TotalGamesPlayed = children.Sum(c => c.GamesPlayed);
            ViewBag.TotalPoints = children.Sum(c => c.TotalPoints);
            ViewBag.AverageLevel = children.Any() ? (int)children.Average(c => c.Level) : 0;

            return View(user);
        }

        // GET: Parent/Children
        public ActionResult Children()
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var user = db.Users.Find(userId.Value);
            if (user == null)
                return HttpNotFound();

            var children = db.Users
                .Where(u => u.ParentEmail == user.Email && u.UserType == "child" && u.IsActive)
                .OrderBy(u => u.FirstName)
                .ToList();

            return View(children);
        }

        // GET: Parent/AddChild
        public ActionResult AddChild()
        {
            return View();
        }

        // POST: Parent/AddChild
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddChild(RegisterViewModel model)
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var parent = db.Users.Find(userId.Value);
            if (parent == null)
                return HttpNotFound();

            try
            {
                // Validate child-specific fields
                if (string.IsNullOrEmpty(model.Username) || string.IsNullOrEmpty(model.PIN))
                {
                    ModelState.AddModelError("", "Username and PIN are required for child accounts");
                    return View(model);
                }

                if (model.PIN.Length < 4)
                {
                    ModelState.AddModelError("PIN", "PIN must be at least 4 digits");
                    return View(model);
                }

                if (!model.Age.HasValue || model.Age < 5 || model.Age > 12)
                {
                    ModelState.AddModelError("Age", "Child age must be between 5 and 12");
                    return View(model);
                }

                // Check if username exists
                if (db.Users.Any(u => u.UsernameChild != null && u.UsernameChild.ToLower() == model.Username.ToLower()))
                {
                    ModelState.AddModelError("Username", "Username already exists");
                    return View(model);
                }

                // Create child account
                // Create child account
                var child = new User
                {
                    FirstName = model.FirstName.Trim(),
                    LastName = model.LastName.Trim(),
                    UsernameChild = model.Username.ToLower().Trim(),
                    Pin = PasswordHelper.HashPassword(model.PIN),
                    UserType = "child",
                    Age = model.Age,
                    ParentEmail = parent.Email,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                db.Users.Add(child);
                db.SaveChanges();

                TempData["SuccessMessage"] = $"Child account created successfully for {child.FirstName}!";
                return RedirectToAction("Children");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Failed to create child account: " + ex.Message);
                return View(model);
            }
        }

        // GET: Parent/ChildProgress/5
        public ActionResult ChildProgress(int id)
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var parent = db.Users.Find(userId.Value);
            if (parent == null)
                return HttpNotFound();

            // Verify this child belongs to this parent
            var child = db.Users.FirstOrDefault(u => u.Id == id && u.ParentEmail == parent.Email && u.UserType == "child");
            if (child == null)
                return HttpNotFound("Child not found or doesn't belong to this parent");

            // Get child's progress
            var progress = db.UserGameProgress
                .Include(p => p.Game)
                .Include(p => p.Game.Category)
                .Where(p => p.UserId == id)
                .OrderByDescending(p => p.LastPlayed)
                .ToList();

            ViewBag.Progress = progress;

            // Get quiz attempts
            var quizAttempts = db.QuizAttempts
                .Include(q => q.Quiz)
                .Include(q => q.Quiz.Game)
                .Where(q => q.UserId == id)
                .OrderByDescending(q => q.AttemptedAt)
                .Take(10)
                .ToList();

            ViewBag.QuizAttempts = quizAttempts;
            ViewBag.CorrectAnswers = quizAttempts.Count(q => q.IsCorrect);
            ViewBag.TotalAttempts = quizAttempts.Count;

            // Get favorites
            var favorites = db.Favorites
                .Include(f => f.Game)
                .Where(f => f.UserId == id)
                .ToList();

            ViewBag.Favorites = favorites;

            // Get recent sessions
            var recentSessions = db.Sessions
                .Where(s => s.UserId == id)
                .OrderByDescending(s => s.LoginTime)
                .Take(5)
                .ToList();

            ViewBag.RecentSessions = recentSessions;

            return View(child);
        }

        // GET: Parent/ChildActivity
        public ActionResult ChildActivity()
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login", "Account");

            var user = db.Users.Find(userId.Value);
            if (user == null)
                return HttpNotFound();

            // Get all children
            var childIds = db.Users
                .Where(u => u.ParentEmail == user.Email && u.UserType == "child")
                .Select(u => u.Id)
                .ToList();

            // Get recent activity across all children
            var recentProgress = db.UserGameProgress
                .Include(p => p.User)
                .Include(p => p.Game)
                .Where(p => childIds.Contains(p.UserId))
                .OrderByDescending(p => p.LastPlayed)
                .Take(20)
                .ToList();

            ViewBag.RecentProgress = recentProgress;

            // Get recent quiz attempts
            var recentQuizzes = db.QuizAttempts
                .Include(q => q.User)
                .Include(q => q.Quiz)
                .Include(q => q.Quiz.Game)
                .Where(q => childIds.Contains(q.UserId))
                .OrderByDescending(q => q.AttemptedAt)
                .Take(20)
                .ToList();

            ViewBag.RecentQuizzes = recentQuizzes;

            // Get recent logins
            var recentLogins = db.Sessions
                .Include(s => s.User)
                .Where(s => childIds.Contains(s.UserId))
                .OrderByDescending(s => s.LoginTime)
                .Take(20)
                .ToList();

            ViewBag.RecentLogins = recentLogins;

            return View();
        }

        // POST: Parent/DeactivateChild
        [HttpPost]
        public JsonResult DeactivateChild(int childId)
        {
            try
            {
                var userId = AuthHelper.GetUserId();
                if (!userId.HasValue)
                    return Json(new { success = false, message = "Not authenticated" });

                var parent = db.Users.Find(userId.Value);
                if (parent == null)
                    return Json(new { success = false, message = "Parent not found" });

                // Verify this child belongs to this parent
                var child = db.Users.FirstOrDefault(u => u.Id == childId && u.ParentEmail == parent.Email && u.UserType == "child");
                if (child == null)
                    return Json(new { success = false, message = "Child not found or doesn't belong to this parent" });

                child.IsActive = false;
                db.SaveChanges();

                return Json(new { success = true, message = "Child account deactivated" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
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

