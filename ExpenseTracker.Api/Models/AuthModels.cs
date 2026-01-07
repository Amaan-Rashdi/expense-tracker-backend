// File: Models/AuthModels.cs
namespace ExpenseTracker.Api.Models
{
    // Login ke liye frontend se aane wala data
    public class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    // Successful login ke baad frontend ko bheja jane wala data
    public class LoginResponse
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public List<string> Permissions { get; set; }
    }

    // Naya user create karne ke liye payload
    public class CreateUserRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public int RoleID { get; set; }
    }

    // User update karne ke liye payload
    public class UpdateUserRequest
    {
        public string Username { get; set; }
        public int RoleID { get; set; }
        public bool IsActive { get; set; }
    }

    // Frontend ko bhejne ke liye User ka data
    public class UserDto
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public int RoleID { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        public string Password { get; set; }
    }

    // Nayi permission create karne ke liye payload
    public class CreatePermissionRequest
    {
        public string PermissionName { get; set; }
        public string Description { get; set; }
    }

    // Frontend ko bhejne ke liye Permission ka data
    public class PermissionDto
    {
        public int PermissionID { get; set; }
        public string PermissionName { get; set; }
        public string Description { get; set; }
    }
}

