using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using KidsLearnMVC.DAL;
using KidsLearnMVC.Helpers;

namespace KidsLearnMVC.Controllers
{
    public class HomeController : Controller
    {
        private KidsLearnContext db = new KidsLearnContext();

        // GET: Home/Index
        public ActionResult Index()
        {
            ViewBag.TotalGames = db.Games.Count(g => g.IsPublished);
            ViewBag.TotalUsers = db.Users.Count(u => u.IsActive);
            ViewBag.TotalPlays = db.UserGameProgress.Sum(g => (int?)g.Plays) ?? 0;

            // Get featured games
            var featuredGames = db.Games
                .Where(g => g.IsPublished)
                .Include(g => g.Category)
                .OrderByDescending(g => g.Points)
                .Take(6)
                .ToList();

            return View(featuredGames);
        }

        // GET: Home/Browse
        public ActionResult Browse(string search, int? categoryId, string difficulty, string sortBy)
        {
            var query = db.Games.Include(g => g.Category).Where(g => g.IsPublished);

            // Search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(g => g.Name.Contains(search) || g.Description.Contains(search));
                ViewBag.Search = search;
            }

            // Category filter
            if (categoryId.HasValue)
            {
                query = query.Where(g => g.CategoryId == categoryId.Value);
                ViewBag.CategoryId = categoryId;
            }

            // Difficulty filter
            if (!string.IsNullOrEmpty(difficulty))
            {
                query = query.Where(g => g.Difficulty == difficulty);
                ViewBag.Difficulty = difficulty;
            }

            // Sorting
            switch (sortBy)
            {
                case "popular":
                    query = query.OrderByDescending(g => g.Points);
                    break;
                case "newest":
                    query = query.OrderByDescending(g => g.CreatedAt);
                    break;
                case "quickest":
                    query = query.OrderBy(g => g.EstimatedMinutes);
                    break;
                default:
                    query = query.OrderBy(g => g.Name);
                    break;
            }

            ViewBag.SortBy = sortBy;
            ViewBag.Categories = db.Categories.Where(c => c.IsActive).ToList();

            var games = query.ToList();
            return View(games);
        }

        // GET: Home/GameDetails/5
        public ActionResult GameDetails(int id)
        {
            var game = db.Games
                .Include(g => g.Category)
                .Include(g => g.Ratings)
                .Include(g => g.CreatedBy)
                .FirstOrDefault(g => g.Id == id);

            if (game == null)
            {
                return HttpNotFound();
            }

            // ViewCount removed - tracking through UserGameProgresses instead
            db.SaveChanges();

            // Calculate average rating
            if (game.Ratings.Any())
            {
                game.AverageRating = game.Ratings.Average(r => r.Stars);
                game.TotalRatings = game.Ratings.Count();
            }

            // Check if current user has favorited this game
            if (AuthHelper.IsAuthenticated())
            {
                var userId = AuthHelper.GetUserId();
                ViewBag.IsFavorited = db.Favorites.Any(f => f.UserId == userId && f.GameId == id);
                ViewBag.UserRating = db.Ratings.FirstOrDefault(r => r.UserId == userId && r.GameId == id);
            }

            // Get related games (same category)
            ViewBag.RelatedGames = db.Games
                .Where(g => g.CategoryId == game.CategoryId && g.Id != id && g.IsPublished)
                .OrderByDescending(g => g.Points)
                .Take(3)
                .ToList();

            return View(game);
        }

        // POST: Home/AddFavorite
        [HttpPost]
        [RequireAuth]
        public JsonResult AddFavorite(int gameId)
        {
            try
            {
                var userId = AuthHelper.GetUserId();
                if (!userId.HasValue)
                {
                    return Json(new { success = false, message = "Not authenticated" });
                }

                // Check if already favorited
                if (db.Favorites.Any(f => f.UserId == userId && f.GameId == gameId))
                {
                    return Json(new { success = false, message = "Already in favorites" });
                }

                var favorite = new Models.Favorite
                {
                    UserId = userId.Value,
                    GameId = gameId,
                    CreatedAt = DateTime.Now
                };

                db.Favorites.Add(favorite);
                db.SaveChanges();

                return Json(new { success = true, message = "Added to favorites!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/RemoveFavorite
        [HttpPost]
        [RequireAuth]
        public JsonResult RemoveFavorite(int gameId)
        {
            try
            {
                var userId = AuthHelper.GetUserId();
                if (!userId.HasValue)
                {
                    return Json(new { success = false, message = "Not authenticated" });
                }

                var favorite = db.Favorites.FirstOrDefault(f => f.UserId == userId && f.GameId == gameId);
                if (favorite != null)
                {
                    db.Favorites.Remove(favorite);
                    db.SaveChanges();
                }

                return Json(new { success = true, message = "Removed from favorites" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/RateGame
        [HttpPost]
        [RequireAuth]
        public JsonResult RateGame(int gameId, int stars, string comment)
        {
            try
            {
                var userId = AuthHelper.GetUserId();
                if (!userId.HasValue)
                {
                    return Json(new { success = false, message = "Not authenticated" });
                }

                if (stars < 1 || stars > 5)
                {
                    return Json(new { success = false, message = "Rating must be between 1 and 5" });
                }

                // Check if user already rated this game
                var existingRating = db.Ratings.FirstOrDefault(r => r.UserId == userId && r.GameId == gameId);
                
                if (existingRating != null)
                {
                    // Update existing rating
                    existingRating.Stars = stars;
                    existingRating.Comment = comment;
                    existingRating.CreatedAt = DateTime.Now;
                }
                else
                {
                    // Create new rating
                    var rating = new Models.Rating
                    {
                        UserId = userId.Value,
                        GameId = gameId,
                        Stars = stars,
                        Comment = comment,
                        CreatedAt = DateTime.Now
                    };
                    db.Ratings.Add(rating);
                }

                db.SaveChanges();

                return Json(new { success = true, message = "Rating submitted!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/About
        public ActionResult About()
        {
            return View();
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
