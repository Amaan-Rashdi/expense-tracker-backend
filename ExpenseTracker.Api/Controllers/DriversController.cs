using ExpenseTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DriversController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        public DriversController(IConfiguration configuration) { _configuration = configuration; }
        private string GetConnectionString() => _configuration.GetConnectionString("DefaultConnection");

        [HttpGet]
        public async Task<IActionResult> GetAllDrivers()
        {
            var drivers = new List<Driver>();
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = "SELECT * FROM Drivers WHERE IsDeleted = 0 ORDER BY Name";
                using (var command = new SqlCommand(sql, connection))
                {
                    var reader = await command.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        drivers.Add(new Driver
                        {
                            DriverID = (int)reader["DriverID"],
                            Name = reader["Name"].ToString(),
                            LicenseNumber = reader["LicenseNumber"]?.ToString(),
                            ContactNumber = reader["ContactNumber"]?.ToString(),
                            Address = reader["Address"]?.ToString()
                        });
                    }
                }
            }
            return Ok(drivers);
        }

        [HttpPost]
        public async Task<IActionResult> CreateDriver([FromBody] Driver driver)
        {
            if (driver == null || string.IsNullOrWhiteSpace(driver.Name))
            {
                return BadRequest("Driver name is required.");
            }
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = @"
                    INSERT INTO Drivers (Name, LicenseNumber, ContactNumber, Address) 
                    OUTPUT INSERTED.DriverID
                    VALUES (@Name, @LicenseNumber, @ContactNumber, @Address);";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Name", driver.Name);
                    command.Parameters.AddWithValue("@LicenseNumber", (object)driver.LicenseNumber ?? DBNull.Value);
                    command.Parameters.AddWithValue("@ContactNumber", (object)driver.ContactNumber ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Address", (object)driver.Address ?? DBNull.Value);

                    var newId = (int)await command.ExecuteScalarAsync();
                    driver.DriverID = newId;
                    return CreatedAtAction(nameof(GetAllDrivers), new { id = newId }, driver);
                }
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDriver(int id, [FromBody] Driver driver)
        {
            if (driver == null || id != driver.DriverID || string.IsNullOrWhiteSpace(driver.Name))
            {
                return BadRequest("Invalid driver data.");
            }
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = @"
                    UPDATE Drivers SET 
                        Name = @Name, 
                        LicenseNumber = @LicenseNumber, 
                        ContactNumber = @ContactNumber, 
                        Address = @Address 
                    WHERE DriverID = @DriverID AND IsDeleted = 0;";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", id);
                    command.Parameters.AddWithValue("@Name", driver.Name);
                    command.Parameters.AddWithValue("@LicenseNumber", (object)driver.LicenseNumber ?? DBNull.Value);
                    command.Parameters.AddWithValue("@ContactNumber", (object)driver.ContactNumber ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Address", (object)driver.Address ?? DBNull.Value);

                    var rowsAffected = await command.ExecuteNonQueryAsync();
                    if (rowsAffected == 0) return NotFound();
                }
            }
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDriver(int id)
        {
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = "UPDATE Drivers SET IsDeleted = 1 WHERE DriverID = @DriverID;";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", id);
                    var rowsAffected = await command.ExecuteNonQueryAsync();
                    if (rowsAffected == 0) return NotFound();
                }
            }
            return NoContent();
        }
    }
}
