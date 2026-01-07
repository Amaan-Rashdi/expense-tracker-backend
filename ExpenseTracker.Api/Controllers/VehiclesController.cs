using ExpenseTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VehiclesController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        public VehiclesController(IConfiguration configuration) { _configuration = configuration; }
        private string GetConnectionString() => _configuration.GetConnectionString("DefaultConnection");

        [HttpGet]
        public async Task<IActionResult> GetAllVehicles()
        {
            var vehicles = new List<Vehicle>();
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = "SELECT * FROM Vehicles WHERE IsDeleted = 0 ORDER BY RegistrationNumber";
                using (var command = new SqlCommand(sql, connection))
                {
                    var reader = await command.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        vehicles.Add(new Vehicle
                        {
                            VehicleID = (int)reader["VehicleID"],
                            RegistrationNumber = reader["RegistrationNumber"].ToString(),
                         
                        });
                    }
                }
            }
            return Ok(vehicles);
        }

        [HttpPost]
        public async Task<IActionResult> CreateVehicle([FromBody] Vehicle vehicle)
        {
            if (vehicle == null || string.IsNullOrWhiteSpace(vehicle.RegistrationNumber))
            {
                return BadRequest("Vehicle Registration Number is required.");
            }
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = @"
                    INSERT INTO Vehicles (RegistrationNumber) 
                    OUTPUT INSERTED.VehicleID
                    VALUES (@RegistrationNumber);";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@RegistrationNumber", vehicle.RegistrationNumber);
               

                    var newId = (int)await command.ExecuteScalarAsync();
                    vehicle.VehicleID = newId;
                    return CreatedAtAction(nameof(GetAllVehicles), new { id = newId }, vehicle);
                }
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVehicle(int id, [FromBody] Vehicle vehicle)
        {
            if (vehicle == null || id != vehicle.VehicleID || string.IsNullOrWhiteSpace(vehicle.RegistrationNumber))
            {
                return BadRequest("Invalid vehicle data.");
            }
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = @"
                    UPDATE Vehicles SET 
                        RegistrationNumber = @RegistrationNumber
                        
                    WHERE VehicleID = @VehicleID AND IsDeleted = 0;";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@VehicleID", id);
                    command.Parameters.AddWithValue("@RegistrationNumber", vehicle.RegistrationNumber);
                   

                    var rowsAffected = await command.ExecuteNonQueryAsync();
                    if (rowsAffected == 0) return NotFound();
                }
            }
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                var sql = "UPDATE Vehicles SET IsDeleted = 1 WHERE VehicleID = @VehicleID;";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@VehicleID", id);
                    var rowsAffected = await command.ExecuteNonQueryAsync();
                    if (rowsAffected == 0) return NotFound();
                }
            }
            return NoContent();
        }
    }
}
