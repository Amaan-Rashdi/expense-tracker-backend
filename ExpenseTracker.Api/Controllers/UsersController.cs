// File: Controllers/UsersController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ExpenseTracker.Api.Models;

namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public UsersController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        // GET: api/Users
        // Sabhi users ki list unke role ke naam ke saath get karta hai
        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = new List<UserDto>();
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = @"
                        SELECT u.UserID, u.Username, u.RoleID, r.RoleName, u.IsActive, u.PasswordHash
                        FROM Users u
                        JOIN Roles r ON u.RoleID = r.RoleID
                        ORDER BY u.Username;";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        var reader = await command.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            users.Add(new UserDto
                            {
                                UserID = (int)reader["UserID"],
                                Username = (string)reader["Username"],
                                RoleID = (int)reader["RoleID"],
                                RoleName = (string)reader["RoleName"],
                                IsActive = (bool)reader["IsActive"]
                            });
                        }
                    }
                }
                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        // --- NEW METHOD ---
        // GET: api/Users/{id}/permissions
        // Ek specific user ki saari permissions get karta hai
        [HttpGet("{id}/permissions")]
        public async Task<IActionResult> GetUserPermissions(int id)
        {
            var permissions = new List<PermissionDto>();
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    // Yeh query User, Role, RolePermissions, aur Permissions tables ko join karti hai
                    var sql = @"
                        SELECT p.PermissionID, p.PermissionName, p.Description
                        FROM Permissions p
                        JOIN RolePermissions rp ON p.PermissionID = rp.PermissionID
                        JOIN Users u ON rp.RoleID = u.RoleID
                        WHERE u.UserID = @UserID;";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@UserID", id);
                        var reader = await command.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            permissions.Add(new PermissionDto
                            {
                                PermissionID = (int)reader["PermissionID"],
                                PermissionName = (string)reader["PermissionName"],
                                Description = reader["Description"] as string
                            });
                        }
                    }
                }
                return Ok(permissions);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        // PUT: api/Users/{id}
        // Ek user ko update karta hai (jaise RoleID ya IsActive status)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest payload)
        {
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = @"UPDATE Users SET Username = @Username, RoleID = @RoleID, IsActive = @IsActive WHERE UserID = @UserID";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@UserID", id);
                        command.Parameters.AddWithValue("@Username", payload.Username);
                        command.Parameters.AddWithValue("@RoleID", payload.RoleID);
                        command.Parameters.AddWithValue("@IsActive", payload.IsActive);

                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        if (rowsAffected == 0)
                        {
                            return NotFound(new { message = "User not found." });
                        }
                        return Ok(new { message = "User updated successfully." });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
    }
}

