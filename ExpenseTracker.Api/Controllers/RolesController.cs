using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ExpenseTracker.Api.Models;
using System.Data;

namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RolesController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public RolesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        // GET: api/Roles
        // Sabhi roles ki list get karta hai (RoleID aur RoleName)
        [HttpGet]
        public async Task<IActionResult> GetRoles()
        {
            var roles = new List<Role>();
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = "SELECT RoleID, RoleName FROM Roles ORDER BY RoleName;";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        var reader = await command.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            roles.Add(new Role
                            {
                                RoleID = (int)reader["RoleID"],
                                RoleName = (string)reader["RoleName"]
                            });
                        }
                    }
                }
                return Ok(roles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        // POST: api/Roles
        // Ek naya role create karta hai
        [HttpPost]
        public async Task<IActionResult> CreateRole([FromBody] Role newRole)
        {
            if (newRole == null || string.IsNullOrWhiteSpace(newRole.RoleName))
            {
                return BadRequest("RoleName is required.");
            }

            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = "INSERT INTO Roles (RoleName) OUTPUT INSERTED.RoleID, INSERTED.RoleName VALUES (@RoleName);";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@RoleName", newRole.RoleName);

                        var reader = await command.ExecuteReaderAsync();
                        if (await reader.ReadAsync())
                        {
                            var createdRole = new Role
                            {
                                RoleID = (int)reader["RoleID"],
                                RoleName = (string)reader["RoleName"]
                            };
                            return StatusCode(201, createdRole);
                        }
                        return StatusCode(500, "Failed to create the role.");
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 2627) // Unique constraint violation
            {
                return Conflict(new { message = $"Role '{newRole.RoleName}' already exists." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        // --- NEW METHOD ---
        // POST: api/Roles/{roleId}/permissions
        // Ek role ko permissions assign karta hai
        [HttpPost("{roleId}/permissions")]
        public async Task<IActionResult> AssignPermissionsToRole(int roleId, [FromBody] List<int> permissionIds)
        {
            if (permissionIds == null)
            {
                return BadRequest("Permission IDs list cannot be null.");
            }

            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Pehle us role ki saari purani permissions delete karein
                        var deleteCmd = new SqlCommand("DELETE FROM RolePermissions WHERE RoleID = @RoleID", connection, transaction);
                        deleteCmd.Parameters.AddWithValue("@RoleID", roleId);
                        await deleteCmd.ExecuteNonQueryAsync();

                        // 2. Ab nayi permissions insert karein
                        if (permissionIds.Any())
                        {
                            var permissionsTable = new DataTable();
                            permissionsTable.Columns.Add("RoleID", typeof(int));
                            permissionsTable.Columns.Add("PermissionID", typeof(int));

                            foreach (var pId in permissionIds)
                            {
                                permissionsTable.Rows.Add(roleId, pId);
                            }

                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "RolePermissions";
                                bulkCopy.ColumnMappings.Add("RoleID", "RoleID");
                                bulkCopy.ColumnMappings.Add("PermissionID", "PermissionID");
                                await bulkCopy.WriteToServerAsync(permissionsTable);
                            }
                        }

                        await transaction.CommitAsync();
                        return Ok(new { message = "Permissions updated successfully for the role." });
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(500, $"An error occurred: {ex.Message}");
                    }
                }
            }
        }
    }
}