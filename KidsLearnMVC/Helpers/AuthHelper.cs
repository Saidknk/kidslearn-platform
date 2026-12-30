using System;
using System.Web;
using KidsLearnMVC.Models;

namespace KidsLearnMVC.Helpers
{
    public static class AuthHelper
    {
        private const string USER_ID_KEY = "UserId";
        private const string USER_ROLE_KEY = "UserRole";
        private const string USER_NAME_KEY = "UserName";

        /// <summary>
        /// Check if user is logged in
        /// </summary>
        public static bool IsAuthenticated()
        {
            return HttpContext.Current.Session[USER_ID_KEY] != null;
        }

        /// <summary>
        /// Get current user ID
        /// </summary>
        public static int? GetUserId()
        {
            if (HttpContext.Current.Session[USER_ID_KEY] != null)
            {
                return (int)HttpContext.Current.Session[USER_ID_KEY];
            }
            return null;
        }

        /// <summary>
        /// Get current user role
        /// </summary>
        public static string GetUserRole()
        {
            return HttpContext.Current.Session[USER_ROLE_KEY] as string;
        }

        /// <summary>
        /// Get current user name
        /// </summary>
        public static string GetUserName()
        {
            return HttpContext.Current.Session[USER_NAME_KEY] as string;
        }

        /// <summary>
        /// Check if current user is admin
        /// </summary>
        public static bool IsAdmin()
        {
            return GetUserRole() == "admin";
        }

        /// <summary>
        /// Check if current user is parent
        /// </summary>
        public static bool IsParent()
        {
            return GetUserRole() == "parent";
        }

        /// <summary>
        /// Check if current user is child
        /// </summary>
        public static bool IsChild()
        {
            return GetUserRole() == "child";
        }

        /// <summary>
        /// Login user and create session
        /// </summary>
        public static void LoginUser(User user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            HttpContext.Current.Session[USER_ID_KEY] = user.Id;
            HttpContext.Current.Session[USER_ROLE_KEY] = user.UserType;
            HttpContext.Current.Session[USER_NAME_KEY] = user.FirstName;
        }

        /// <summary>
        /// Logout user and clear session
        /// </summary>
        public static void LogoutUser()
        {
            HttpContext.Current.Session.Clear();
            HttpContext.Current.Session.Abandon();
        }

        /// <summary>
        /// Require authentication (redirect to login if not authenticated)
        /// </summary>
        public static void RequireAuth()
        {
            if (!IsAuthenticated())
            {
                HttpContext.Current.Response.Redirect("/Account/Login");
            }
        }

        /// <summary>
        /// Require admin role (redirect to home if not admin)
        /// </summary>
        public static void RequireAdmin()
        {
            RequireAuth();
            if (!IsAdmin())
            {
                HttpContext.Current.Response.Redirect("/");
            }
        }

        /// <summary>
        /// Require parent role
        /// </summary>
        public static void RequireParent()
        {
            RequireAuth();
            if (!IsParent())
            {
                HttpContext.Current.Response.Redirect("/");
            }
        }

        /// <summary>
        /// Require child role
        /// </summary>
        public static void RequireChild()
        {
            RequireAuth();
            if (!IsChild())
            {
                HttpContext.Current.Response.Redirect("/");
            }
        }
    }
}

