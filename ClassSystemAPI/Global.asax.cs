using System.Linq;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using ClassSystemAPI.Helpers;
using ClassSystemAPI.Models;

namespace ClassSystemAPI
{
    public class WebApiApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            // Tables are managed by hand, so stop EF from checking or changing them
            System.Data.Entity.Database.SetInitializer<ClassSystemContext>(null);

            // Web API FIRST
            GlobalConfiguration.Configure(WebApiConfig.Register);

            // MVC AFTER
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            HashLegacyPasswords();
        }

        // One-time clean-up to turn any plaintext password into a hash
        private static void HashLegacyPasswords()
        {
            try
            {
                using (var db = new ClassSystemContext())
                {
                    db.Configuration.ValidateOnSaveEnabled = false;

                    var plain = db.Users
                        .Where(u => u.PasswordHash != null && !u.PasswordHash.StartsWith("PBKDF2$"))
                        .ToList();

                    foreach (var u in plain)
                    {
                        u.PasswordHash = PasswordHasher.Hash(u.PasswordHash);
                    }

                    if (plain.Count > 0) db.SaveChanges();
                }
            }
            catch
            {
                // Never stop the site from starting. Login still upgrades old passwords one by one.
            }
        }
    }
}