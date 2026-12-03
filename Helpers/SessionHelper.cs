using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementEF.Helpers
{
    public static class SessionHelper
    {
        public static bool IsLoggedIn(Controller controller)
        {
            return !string.IsNullOrEmpty(
                controller.HttpContext.Session.GetString("Username"));
        }
    }
}