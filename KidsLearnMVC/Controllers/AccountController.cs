using System;
using System.Linq;
using System.Web.Mvc;
using KidsLearnMVC.DAL;
using KidsLearnMVC.Models;
using KidsLearnMVC.Models.ViewModels;
using KidsLearnMVC.Helpers;

namespace KidsLearnMVC.Controllers
{
    public class AccountController : Controller
    {
        private KidsLearnContext db = new KidsLearnContext();

        // GET: Account/Register
        public ActionResult Register()
        {
            if (AuthHelper.IsAuthenticated())
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            // First check if UserType is selected
            if (string.IsNullOrEmpty(model.UserType))
            {
                ModelState.AddModelError("UserType", "Please select an account type");
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Validate user type specific fields
                if (model.UserType == "child")
                {
                    if (string.IsNullOrEmpty(model.Username))
                    {
                        ModelState.AddModelError("Username", "Username is required for child accounts");
                        return View(model);
                    }

                    if (string.IsNullOrEmpty(model.PIN))
                    {
                        ModelState.AddModelError("PIN", "PIN is required for child accounts");
                        return View(model);
                    }

                    if (model.PIN.Length < 4)
                    {
                        ModelState.AddModelError("PIN", "PIN must be at least 4 digits");
                        return View(model);
                    }

                    if (!string.IsNullOrEmpty(model.ConfirmPIN) && model.PIN != model.ConfirmPIN)
                    {
                        ModelState.AddModelError("ConfirmPIN", "PIN and Confirm PIN do not match");
                        return View(model);
                    }

                    if (!model.Age.HasValue)
                    {
                        ModelState.AddModelError("Age", "Age is required for child accounts");
                        return View(model);
                    }

                    if (model.Age < 5 || model.Age > 12)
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
                }
                else
                {
                    // Parent or Admin must have email and password
                    if (string.IsNullOrEmpty(model.Email))
                    {
                        ModelState.AddModelError("Email", "Email is required for " + (model.UserType == "admin" ? "admin" : "parent") + " accounts");
                        return View(model);
                    }

                    if (string.IsNullOrEmpty(model.Password))
                    {
                        ModelState.AddModelError("Password", "Password is required");
                        return View(model);
                    }

                    if (model.Password.Length < 6)
                    {
                        ModelState.AddModelError("Password", "Password must be at least 6 characters");
                        return View(model);
                    }

                    // Validate password confirmation
                    if (!string.IsNullOrEmpty(model.ConfirmPassword) && model.Password != model.ConfirmPassword)
                    {
                        ModelState.AddModelError("ConfirmPassword", "Password and Confirm Password do not match");
                        return View(model);
                    }

                    // Trim and validate email
                    string trimmedEmail = model.Email.Trim().ToLower();
                    
                    // Check if email exists
                    if (db.Users.Any(u => u.Email != null && u.Email.ToLower() == trimmedEmail))
                    {
                        ModelState.AddModelError("Email", "This email is already registered");
                        return View(model);
                    }

                    // Validate admin code for admin registration
                    if (model.UserType == "admin")
                    {
                        if (string.IsNullOrEmpty(model.AdminCode))
                        {
                            ModelState.AddModelError("AdminCode", "Admin code is required");
                            return View(model);
                        }
                        
                        if (model.AdminCode != "ADMIN2025")
                        {
                            ModelState.AddModelError("AdminCode", "Invalid admin code");
                            return View(model);
                        }
                    }
                }

                // Create new user
                var user = new User
                {
                    FirstName = model.FirstName.Trim(),
                    LastName = model.LastName.Trim(),
                    Email = model.Email?.ToLower().Trim(),
                    UsernameChild = model.Username?.ToLower().Trim(),
                    Password = !string.IsNullOrEmpty(model.Password) ? PasswordHelper.HashPassword(model.Password) : null,
                    Pin = !string.IsNullOrEmpty(model.PIN) ? PasswordHelper.HashPassword(model.PIN) : null,
                    UserType = model.UserType,
                    Age = model.Age,
                    ParentEmail = model.ParentEmail?.ToLower().Trim(),
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                // Add user to database
                db.Users.Add(user);
                db.SaveChanges();

                // Immediately auto-login the newly registered user
                AuthHelper.LoginUser(user);

                // Create session record for tracking
                var session = new Session
                {
                    UserId = user.Id,
                    LoginTime = DateTime.Now
                };
                db.Sessions.Add(session);

                // Update last login timestamp
                user.LastLoginDate = DateTime.Now;
                db.SaveChanges();

                // Set personalized success message
                TempData["SuccessMessage"] = $"Welcome to KidsLearn, {user.FirstName}! Your {user.UserType} account has been created successfully.";

                // Automatically redirect to appropriate dashboard based on user type
                if (user.UserType == "child")
                    return RedirectToAction("Dashboard", "Child");
                else if (user.UserType == "parent")
                    return RedirectToAction("Dashboard", "Parent");
                else if (user.UserType == "admin")
                    return RedirectToAction("Dashboard", "Admin");
                else
                    return RedirectToAction("Index", "Home");
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                // Get detailed validation errors
                string errorMessage = "Registration failed: ";
                foreach (var validationErrors in dbEx.EntityValidationErrors)
                {
                    foreach (var validationError in validationErrors.ValidationErrors)
                    {
                        errorMessage += $"{validationError.PropertyName}: {validationError.ErrorMessage}; ";
                    }
                }
                ModelState.AddModelError("", errorMessage);
                return View(model);
            }
            catch (Exception ex)
            {
                // Show the inner exception for more details
                string errorMessage = "Registration failed: " + ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += " Inner Exception: " + ex.InnerException.Message;
                    if (ex.InnerException.InnerException != null)
                    {
                        errorMessage += " - " + ex.InnerException.InnerException.Message;
                    }
                }
                ModelState.AddModelError("", errorMessage);
                return View(model);
            }
        }

        // GET: Account/Login
        public ActionResult Login()
        {
            if (AuthHelper.IsAuthenticated())
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            try
            {
                User user = null;

                // Child login: username + PIN
                if (!string.IsNullOrEmpty(model.Username) && !string.IsNullOrEmpty(model.PIN))
                {
                    user = db.Users.FirstOrDefault(u => u.UsernameChild.ToLower() == model.Username.ToLower() && u.IsActive);
                    
                    if (user != null && user.Pin != null)
                    {
                        if (!PasswordHelper.VerifyPassword(model.PIN, user.Pin))
                        {
                            ModelState.AddModelError("", "Invalid username or PIN");
                            return View(model);
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("", "Invalid username or PIN");
                        return View(model);
                    }
                }
                // Adult login: email + password
                else if (!string.IsNullOrEmpty(model.Email) && !string.IsNullOrEmpty(model.Password))
                {
                    user = db.Users.FirstOrDefault(u => u.Email.ToLower() == model.Email.ToLower() && u.IsActive);
                    
                    if (user != null && user.Password != null)
                    {
                        if (!PasswordHelper.VerifyPassword(model.Password, user.Password))
                        {
                            ModelState.AddModelError("", "Invalid email or password");
                            return View(model);
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("", "Invalid email or password");
                        return View(model);
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Please provide login credentials");
                    return View(model);
                }

                // Login successful
                AuthHelper.LoginUser(user);

                // Create session record
                var session = new Session
                {
                    UserId = user.Id,
                    LoginTime = DateTime.Now
                };
                db.Sessions.Add(session);

                // Update last login
                user.LastLoginDate = DateTime.Now;
                db.SaveChanges();

                // Redirect based on user type
                if (user.UserType == "child")
                    return RedirectToAction("Dashboard", "Child");
                else if (user.UserType == "parent")
                    return RedirectToAction("Dashboard", "Parent");
                else if (user.UserType == "admin")
                    return RedirectToAction("Dashboard", "Admin");
                else
                    return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Login failed: " + ex.Message);
                return View(model);
            }
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            AuthHelper.LogoutUser();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Profile
        [RequireAuth]
        public new ActionResult Profile()
        {
            var userId = AuthHelper.GetUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login");
            }

            var user = db.Users.Find(userId.Value);
            if (user == null)
            {
                return HttpNotFound();
            }

            return View(user);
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

