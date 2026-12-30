using System;
using System.Web.Mvc;

namespace KidsLearnMVC.Helpers
{
    /// <summary>
    /// Custom authorization attribute to require authentication
    /// </summary>
    public class RequireAuthAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!AuthHelper.IsAuthenticated())
            {
                filterContext.Result = new RedirectResult("/Account/Login");
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }

    /// <summary>
    /// Require admin role
    /// </summary>
    public class RequireAdminAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!AuthHelper.IsAuthenticated())
            {
                filterContext.Result = new RedirectResult("/Account/Login");
                return;
            }

            if (!AuthHelper.IsAdmin())
            {
                filterContext.Result = new RedirectResult("/");
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }

    /// <summary>
    /// Require parent role
    /// </summary>
    public class RequireParentAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!AuthHelper.IsAuthenticated())
            {
                filterContext.Result = new RedirectResult("/Account/Login");
                return;
            }

            if (!AuthHelper.IsParent())
            {
                filterContext.Result = new RedirectResult("/");
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }

    /// <summary>
    /// Require child role
    /// </summary>
    public class RequireChildAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!AuthHelper.IsAuthenticated())
            {
                filterContext.Result = new RedirectResult("/Account/Login");
                return;
            }

            if (!AuthHelper.IsChild())
            {
                filterContext.Result = new RedirectResult("/");
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }
}

