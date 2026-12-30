using System;
using System.Data.Entity;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using KidsLearnMVC.DAL;

namespace KidsLearnMVC
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            // Set database initializer
            Database.SetInitializer(new KidsLearnInitializer());
            
            AreaRegistration.RegisterAllAreas();
            RouteConfig.RegisterRoutes(RouteTable.Routes);
        }

        protected void Session_Start(object sender, EventArgs e)
        {
            // Initialize session variables
            Session["UserId"] = null;
            Session["UserRole"] = null;
        }
    }
}

