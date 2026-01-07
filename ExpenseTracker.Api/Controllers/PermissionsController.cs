// File: Controllers/PermissionsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ExpenseTracker.Api.Models;

namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PermissionsController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public PermissionsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        // GET: api/Permissions
        // Sabhi available permissions ki list get karta hai
        [HttpGet]
        public async Task<IActionResult> GetPermissions()
        {
            var permissions = new List<PermissionDto>();
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = "SELECT PermissionID, PermissionName, Description FROM Permissions ORDER BY PermissionName;";
                    using (var command = new SqlCommand(sql, connection))
                    {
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
    }
}
