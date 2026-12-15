using System;
using System.Linq;
using System.Data.Entity;

namespace ShoeStore.Services
{
    public class AppUser
    {
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public string RoleName { get; set; }

        public bool IsAdmin
        {
            get
            {
                return string.Equals(RoleName, "Администратор", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(RoleName, "Admin", StringComparison.OrdinalIgnoreCase);
            }
        }

        public bool IsManager
        {
            get
            {
                return string.Equals(RoleName, "Менеджер", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(RoleName, "Manager", StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public class AuthService
    {
        public AppUser Login(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                return null;

            using (var db = new ShoeStoreEntities())
            {
                var user = db.Users
                    .Include("Role")
                    .FirstOrDefault(u => u.Login == login && u.SourcePassword == password);

                if (user == null)
                    return null;

                return new AppUser
                {
                    UserID = user.UserID,
                    FullName = user.FullName,
                    Login = user.Login,
                    RoleName = user.Role == null ? "" : user.Role.RoleName
                };
            }
        }
    }
}
