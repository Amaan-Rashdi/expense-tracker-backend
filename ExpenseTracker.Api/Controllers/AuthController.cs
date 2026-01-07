using ExpenseTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        // POST: api/Auth/login
        // User ko login karta hai aur unke role aur permissions return karta hai
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
        {
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = @"
                        SELECT u.UserID, u.PasswordHash, r.RoleName 
                        FROM Users u
                        JOIN Roles r ON u.RoleID = r.RoleID
                        WHERE u.Username = @Username AND u.IsActive = 1;";

                    var command = new SqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@Username", loginRequest.Username);

                    var reader = await command.ExecuteReaderAsync();
                    if (!reader.Read())
                    {
                        return Unauthorized(new { message = "Invalid username or password." });
                    }

                    var storedHash = (string)reader["PasswordHash"];
                    if (!BCrypt.Net.BCrypt.Verify(loginRequest.Password, storedHash))
                    {
                        return Unauthorized(new { message = "Invalid username or password." });
                    }

                    var loginResponse = new LoginResponse
                    {
                        UserID = (int)reader["UserID"],
                        Username = loginRequest.Username,
                        Role = (string)reader["RoleName"],
                        Permissions = new List<string>()
                    };
                    await reader.CloseAsync();

                    // Ab user ki permissions get karein
                    var permissionsSql = @"
                        SELECT p.PermissionName
                        FROM Permissions p
                        JOIN RolePermissions rp ON p.PermissionID = rp.PermissionID
                        JOIN Users u ON rp.RoleID = u.RoleID
                        WHERE u.UserID = @UserID;";

                    var permissionsCommand = new SqlCommand(permissionsSql, connection);
                    permissionsCommand.Parameters.AddWithValue("@UserID", loginResponse.UserID);
                    var permissionsReader = await permissionsCommand.ExecuteReaderAsync();

                    while (await permissionsReader.ReadAsync())
                    {
                        loginResponse.Permissions.Add((string)permissionsReader["PermissionName"]);
                    }

                    return Ok(loginResponse);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        // POST: api/Auth/users
        // Ek naya user create karta hai
        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest payload)
        {
            if (payload == null || string.IsNullOrWhiteSpace(payload.Username) || string.IsNullOrWhiteSpace(payload.Password) || payload.RoleID <= 0)
            {
                return BadRequest("Username, password, and RoleID are required.");
            }

            try
            {
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(payload.Password);
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = "INSERT INTO Users (Username, PasswordHash, RoleID) VALUES (@Username, @PasswordHash, @RoleID);";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Username", payload.Username);
                        command.Parameters.AddWithValue("@PasswordHash", hashedPassword);
                        command.Parameters.AddWithValue("@RoleID", payload.RoleID);
                        await command.ExecuteNonQueryAsync();
                        return StatusCode(201, new { message = "User created successfully." });
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 2627) // Unique constraint violation
            {
                return Conflict(new { message = $"Username '{payload.Username}' already exists." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        // POST: api/Auth/permissions
        // Ek nayi permission create karta hai
        [HttpPost("permissions")]
        public async Task<IActionResult> CreatePermission([FromBody] CreatePermissionRequest payload)
        {
            if (payload == null || string.IsNullOrWhiteSpace(payload.PermissionName))
            {
                return BadRequest("PermissionName is required.");
            }

            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = "INSERT INTO Permissions (PermissionName, Description) VALUES (@PermissionName, @Description);";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@PermissionName", payload.PermissionName);
                        command.Parameters.AddWithValue("@Description", (object)payload.Description ?? DBNull.Value);
                        await command.ExecuteNonQueryAsync();
                        return StatusCode(201, new { message = "Permission created successfully." });
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 2627)
            {
                return Conflict(new { message = $"Permission '{payload.PermissionName}' already exists." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
    }
}