using AssetAccounting.Models;

namespace AssetAccounting.Security
{
    public static class CurrentUser
    {
        public static event Action? Changed;

        public static User? User { get; private set; }

        public static void Set(User? user)
        {
            User = user;
            Changed?.Invoke();
        }

        public static void Clear()
        {
            User = null;
            Changed?.Invoke();
        }

        public static bool IsInRole(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName) || User is null)
                return false;

            return string.Equals(
                User.Role?.Name,
                roleName,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool HasRoleId(int roleId)
        {
            return User is not null && User.RoleId == roleId;
        }
    }
}