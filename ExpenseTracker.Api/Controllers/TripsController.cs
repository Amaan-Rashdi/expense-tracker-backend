// File: Controllers/TripsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using ExpenseTracker.Api.Models; // Import the models namespace

namespace ExpenseTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TripsController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public TripsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection");
        }

        [HttpPost]
        public async Task<IActionResult> CreateTrip([FromBody] TripPayload payload)
        {
            if (payload == null)
            {
                return BadRequest("Invalid payload");
            }

            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        int routeNumber = 1; // Default for a new vehicle or unassigned vehicle
                        if (payload.HeaderData.VehicleID > 0 && payload.HeaderData.VehicleID > 0)
                        {
                            var countSql = "SELECT COUNT(TripID) FROM Trips WHERE VehicleID = @VehicleID AND IsDeleted = 0";
                            var countCommand = new SqlCommand(countSql, connection, transaction);
                            countCommand.Parameters.AddWithValue("@VehicleID", payload.HeaderData.VehicleID);
                            var existingTripsCount = (int)await countCommand.ExecuteScalarAsync();
                            routeNumber = existingTripsCount + 1;
                        }

                        var tripSql = @"
                            INSERT INTO Trips (TripName, ReturnTripName, StartDate, EndDate, InitialAmount, FareKarachi, FareReturn, DriverID, VehicleID, Route, IsGoFareReceived, IsReturnFareReceived)
                            OUTPUT INSERTED.TripID
                            VALUES (@TripName, @ReturnTripName, @StartDate, @EndDate, @InitialAmount, @FareKarachi, @FareReturn, @DriverID, @VehicleID, @Route, @IsGoFareReceived, @IsReturnFareReceived);";

                        var tripCommand = new SqlCommand(tripSql, connection, transaction);
                        tripCommand.Parameters.AddWithValue("@TripName", payload.HeaderData.TripName);
                        tripCommand.Parameters.AddWithValue("@ReturnTripName", payload.HeaderData.ReturnTripName);

                        // Ensure dates are stored as date-only (no time component)
                        tripCommand.Parameters.Add("@StartDate", SqlDbType.Date).Value = payload.HeaderData.StartDate.Date;
                        tripCommand.Parameters.Add("@EndDate", SqlDbType.Date).Value = payload.HeaderData.EndDate.Date;
                        tripCommand.Parameters.AddWithValue("@InitialAmount", payload.HeaderData.InitialAmount);
                        tripCommand.Parameters.AddWithValue("@FareKarachi", payload.FareKarachi);
                        tripCommand.Parameters.AddWithValue("@FareReturn", payload.FareReturn);
                        tripCommand.Parameters.AddWithValue("@DriverID", payload.HeaderData.DriverID);
                        tripCommand.Parameters.AddWithValue("@VehicleID", payload.HeaderData.VehicleID);
                        tripCommand.Parameters.AddWithValue("@Route", routeNumber);
                        tripCommand.Parameters.AddWithValue("@IsGoFareReceived", payload.IsGoFareReceived);
                        tripCommand.Parameters.AddWithValue("@IsReturnFareReceived", payload.IsReturnFareReceived);

                        var newTripId = (int)await tripCommand.ExecuteScalarAsync();

                        // --- Miscellaneous Expenses with Explicit Mapping ---
                        if (payload.MiscExpenses != null && payload.MiscExpenses.Any())
                        {
                            var miscExpensesTable = new DataTable();
                            miscExpensesTable.Columns.Add("TripID", typeof(int));
                            miscExpensesTable.Columns.Add("ExpenseName", typeof(string));
                            miscExpensesTable.Columns.Add("Amount", typeof(decimal));
                            miscExpensesTable.Columns.Add("IsSpecial", typeof(bool));

                            foreach (var expense in payload.MiscExpenses)
                            {
                                miscExpensesTable.Rows.Add(newTripId, expense.Name, expense.Amount, expense.IsSpecial);
                            }

                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "MiscExpenses";
                                bulkCopy.ColumnMappings.Add("TripID", "TripID");
                                bulkCopy.ColumnMappings.Add("ExpenseName", "ExpenseName");
                                bulkCopy.ColumnMappings.Add("Amount", "Amount");
                                bulkCopy.ColumnMappings.Add("IsSpecial", "IsSpecial");
                                await bulkCopy.WriteToServerAsync(miscExpensesTable);
                            }
                        }

                        // --- Diesel Entries with Explicit Mapping (UPDATED with IsPaid) ---
                        if (payload.DieselEntries != null && payload.DieselEntries.Any())
                        {
                            var dieselEntriesTable = new DataTable();
                            dieselEntriesTable.Columns.Add("TripID", typeof(int));
                            dieselEntriesTable.Columns.Add("Liters", typeof(decimal));
                            dieselEntriesTable.Columns.Add("Rate", typeof(decimal));
                            dieselEntriesTable.Columns.Add("IsPaid", typeof(bool));

                            foreach (var entry in payload.DieselEntries)
                            {
                                dieselEntriesTable.Rows.Add(newTripId, entry.Ltr, entry.Rate, entry.IsPaid);
                            }

                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "DieselEntries";
                                bulkCopy.ColumnMappings.Add("TripID", "TripID");
                                bulkCopy.ColumnMappings.Add("Liters", "Liters");
                                bulkCopy.ColumnMappings.Add("Rate", "Rate");
                                bulkCopy.ColumnMappings.Add("IsPaid", "IsPaid");
                                await bulkCopy.WriteToServerAsync(dieselEntriesTable);
                            }
                        }

                        if (payload.OtherCharges != null && payload.OtherCharges.Any())
                        {
                            var otherChargesTable = new DataTable();
                            otherChargesTable.Columns.Add("TripID", typeof(int));
                            otherChargesTable.Columns.Add("ChargeName", typeof(string));
                            otherChargesTable.Columns.Add("Amount", typeof(decimal));

                            foreach (var charge in payload.OtherCharges)
                            {
                                otherChargesTable.Rows.Add(newTripId, charge.Name, charge.Amount);
                            }

                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "OtherCharges";
                                bulkCopy.ColumnMappings.Add("TripID", "TripID");
                                bulkCopy.ColumnMappings.Add("ChargeName", "ChargeName");
                                bulkCopy.ColumnMappings.Add("Amount", "Amount");
                                await bulkCopy.WriteToServerAsync(otherChargesTable);
                            }
                        }

                        await transaction.CommitAsync();
                        return Ok(new { message = "Trip created successfully", tripId = newTripId });
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(500, $"An error occurred: {ex.Message}");
                    }
                }
            }
        }

        [HttpGet("next-id")]
        public async Task<IActionResult> GetNextTripId()
        {
            int nextTripId = 1; // Default to 1 if no trips exist
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sql = "SELECT TOP 1 TripID FROM Trips ORDER BY TripID DESC";
                    using (var command = new SqlCommand(sql, connection))
                    {
                        var result = await command.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            nextTripId = Convert.ToInt32(result) + 1;
                        }
                    }
                }
                return Ok(new { nextTripId = nextTripId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while fetching the next trip ID: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetTrip(int id)
        {
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();

                    // 1. Fetch main trip data
                    var tripSql = @"
                        SELECT
                            t.*,
                            d.Name AS DriverName,
                            v.RegistrationNumber AS VehicleRegistrationNumber
                        FROM 
                            Trips t
                        LEFT JOIN 
                            Drivers d ON t.DriverID = d.DriverID
                        LEFT JOIN 
                            Vehicles v ON t.VehicleID = v.VehicleID
                        WHERE 
                            t.TripID = @TripID AND t.IsDeleted = 0";
                    var tripCommand = new SqlCommand(tripSql, connection);
                    tripCommand.Parameters.AddWithValue("@TripID", id);

                    var tripReader = await tripCommand.ExecuteReaderAsync();
                    if (!tripReader.Read())
                    {
                        return NotFound(new { message = "Trip not found or has been deleted." });
                    }

                    var tripData = new Dictionary<string, object>();
                    for (int i = 0; i < tripReader.FieldCount; i++)
                    {
                        var columnName = tripReader.GetName(i);
                        var value = tripReader.GetValue(i);

                        // Format dates to YYYY-MM-DD
                        if (value is DateTime dateValue && (columnName == "StartDate" || columnName == "EndDate"))
                        {
                            tripData[columnName] = dateValue.ToString("yyyy-MM-dd");
                        }
                        else
                        {
                            tripData[columnName] = value;
                        }
                    }
                    await tripReader.CloseAsync();

                    // 2. Fetch miscellaneous expenses
                    var miscExpensesSql = "SELECT * FROM MiscExpenses WHERE TripID = @TripID";
                    var miscCommand = new SqlCommand(miscExpensesSql, connection);
                    miscCommand.Parameters.AddWithValue("@TripID", id);
                    var miscReader = await miscCommand.ExecuteReaderAsync();
                    var miscExpenses = new List<Dictionary<string, object>>();
                    while (await miscReader.ReadAsync())
                    {
                        var expense = new Dictionary<string, object>();
                        for (int i = 0; i < miscReader.FieldCount; i++)
                        {
                            expense[miscReader.GetName(i)] = miscReader.GetValue(i);
                        }
                        miscExpenses.Add(expense);
                    }
                    await miscReader.CloseAsync();

                    // 3. Fetch diesel entries
                    var dieselEntriesSql = "SELECT * FROM DieselEntries WHERE TripID = @TripID";
                    var dieselCommand = new SqlCommand(dieselEntriesSql, connection);
                    dieselCommand.Parameters.AddWithValue("@TripID", id);
                    var dieselReader = await dieselCommand.ExecuteReaderAsync();
                    var dieselEntries = new List<Dictionary<string, object>>();
                    while (await dieselReader.ReadAsync())
                    {
                        var entry = new Dictionary<string, object>();
                        for (int i = 0; i < dieselReader.FieldCount; i++)
                        {
                            entry[dieselReader.GetName(i)] = dieselReader.GetValue(i);
                        }
                        dieselEntries.Add(entry);
                    }
                    await dieselReader.CloseAsync();

                    // 4. Fetch other charges
                    var otherChargesSql = "SELECT * FROM OtherCharges WHERE TripID = @TripID";
                    var otherChargesCommand = new SqlCommand(otherChargesSql, connection);
                    otherChargesCommand.Parameters.AddWithValue("@TripID", id);
                    var otherChargesReader = await otherChargesCommand.ExecuteReaderAsync();
                    var otherCharges = new List<object>();
                    while (await otherChargesReader.ReadAsync())
                    {
                        otherCharges.Add(new
                        {
                            OtherChargeID = otherChargesReader["OtherChargeID"],
                            ChargeName = otherChargesReader["ChargeName"],
                            Amount = otherChargesReader["Amount"]
                        });
                    }
                    await otherChargesReader.CloseAsync();

                    // 5. Combine all data into a single response
                    var response = new
                    {
                        tripDetails = tripData,
                        miscExpenses = miscExpenses,
                        dieselEntries = dieselEntries,
                        otherCharges = otherCharges
                    };

                    return Ok(response);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

     

        [HttpGet]
        public async Task<IActionResult> GetAllTrips([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var trips = new List<object>();
            try
            {
                using (var connection = new SqlConnection(GetConnectionString()))
                {
                    await connection.OpenAsync();
                    var sqlBuilder = new StringBuilder(@"
                        WITH MiscSum AS (SELECT TripID, SUM(Amount) AS TotalMisc FROM MiscExpenses GROUP BY TripID),
                        DieselSum AS (SELECT TripID, SUM(Liters * Rate) AS TotalDiesel FROM DieselEntries  GROUP BY TripID),
                        OtherSum AS (SELECT TripID, SUM(Amount) AS TotalOther FROM OtherCharges GROUP BY TripID),
                        DieselCount AS (
                            SELECT TripID, 
                                   COUNT(*) as TotalEntries, 
                                   SUM(CASE WHEN IsPaid = 1 THEN 1 ELSE 0 END) as PaidEntries
                            FROM DieselEntries
                            GROUP BY TripID
                        )
                        SELECT 
                            t.TripID, t.TripName, t.StartDate, t.EndDate, t.Route,
                            v.RegistrationNumber AS vehicle,
                            (t.FareKarachi + t.FareReturn) AS TotalIncome,
                            (ISNULL(ms.TotalMisc, 0) + ISNULL(ds.TotalDiesel, 0) + ISNULL(os.TotalOther, 0)) AS TotalExpense,
                            t.IsGoFareReceived,
                            t.IsReturnFareReceived,
                            ISNULL(dc.PaidEntries, 0) AS PaidDieselEntries,
                            (ISNULL(dc.TotalEntries, 0) - ISNULL(dc.PaidEntries, 0)) AS UnpaidDieselEntries,
                            ISNULL(dc.TotalEntries, 0) as TotalDieselEntries
                        FROM Trips t
                        LEFT JOIN MiscSum ms ON t.TripID = ms.TripID
                        LEFT JOIN DieselSum ds ON t.TripID = ds.TripID
                        LEFT JOIN OtherSum os ON t.TripID = os.TripID
                        LEFT JOIN Vehicles v ON t.VehicleID = v.VehicleID
                        LEFT JOIN DieselCount dc ON t.TripID = dc.TripID
                        WHERE t.IsDeleted = 0");
                    var command = new SqlCommand();
                    if (startDate.HasValue)
                    {
                        sqlBuilder.Append(" AND t.EndDate >= @StartDate");
                        command.Parameters.AddWithValue("@StartDate", startDate.Value);
                    }
                    if (endDate.HasValue)
                    {
                        sqlBuilder.Append(" AND t.StartDate <= @EndDate");
                        command.Parameters.AddWithValue("@EndDate", endDate.Value);
                    }
                    sqlBuilder.Append(" ORDER BY t.TripID DESC");
                    command.CommandText = sqlBuilder.ToString();
                    command.Connection = connection;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var totalIncome = Convert.ToDecimal(reader["TotalIncome"]);
                            var totalExpense = Convert.ToDecimal(reader["TotalExpense"]);
                            trips.Add(new
                            {
                                tripID = reader["TripID"],
                                tripName = reader["TripName"],
                                startDate = reader["StartDate"],
                                endDate = reader["EndDate"],
                                route = reader["Route"] != DBNull.Value ? reader["Route"] : "N/A",
                                vehicle = reader["vehicle"] != DBNull.Value ? reader["vehicle"] : "N/A",
                                totalIncome = totalIncome,
                                totalExpense = totalExpense,
                                remaining = totalIncome - totalExpense,
                                isGoFareReceived = reader["IsGoFareReceived"],
                                isReturnFareReceived = reader["IsReturnFareReceived"],
                                paidDieselEntries = reader["PaidDieselEntries"],
                                unpaidDieselEntries = reader["UnpaidDieselEntries"],
                                totalDieselEntries = reader["TotalDieselEntries"]
                            });
                        }
                    }
                }
                return Ok(trips);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTrip(int id, [FromBody] TripPayload payload)
        {
            if (payload == null)
            {
                return BadRequest("Invalid payload");
            }

            using (var connection = new SqlConnection(GetConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // UPDATED: Added the new fare received columns to the UPDATE statement
                        var tripSql = @"
                            UPDATE Trips SET
                                TripName = @TripName,
                                ReturnTripName = @ReturnTripName,
                                StartDate = @StartDate,
                                EndDate = @EndDate,
                                InitialAmount = @InitialAmount,
                                FareKarachi = @FareKarachi,
                                FareReturn = @FareReturn,
                                DriverID = @DriverID,
                                VehicleID = @VehicleID,
                                IsGoFareReceived = @IsGoFareReceived,
                                IsReturnFareReceived = @IsReturnFareReceived
                            WHERE TripID = @TripID;";

                        var tripCommand = new SqlCommand(tripSql, connection, transaction);
                        tripCommand.Parameters.AddWithValue("@TripID", id);
                        tripCommand.Parameters.AddWithValue("@TripName", payload.HeaderData.TripName);
                        tripCommand.Parameters.AddWithValue("@ReturnTripName", payload.HeaderData.ReturnTripName);

                        // Ensure dates are stored as date-only (no time component)
                        tripCommand.Parameters.Add("@StartDate", SqlDbType.Date).Value = payload.HeaderData.StartDate.Date;
                        tripCommand.Parameters.Add("@EndDate", SqlDbType.Date).Value = payload.HeaderData.EndDate.Date;
                        tripCommand.Parameters.AddWithValue("@InitialAmount", payload.HeaderData.InitialAmount);
                        tripCommand.Parameters.AddWithValue("@FareKarachi", payload.FareKarachi);
                        tripCommand.Parameters.AddWithValue("@FareReturn", payload.FareReturn);
                        tripCommand.Parameters.AddWithValue("@DriverID", (object)payload.HeaderData.DriverID ?? DBNull.Value);
                        tripCommand.Parameters.AddWithValue("@VehicleID", (object)payload.HeaderData.VehicleID ?? DBNull.Value);
                        tripCommand.Parameters.AddWithValue("@IsGoFareReceived", payload.IsGoFareReceived);
                        tripCommand.Parameters.AddWithValue("@IsReturnFareReceived", payload.IsReturnFareReceived);
                        await tripCommand.ExecuteNonQueryAsync();

                        // Delete existing related records
                        var deleteMiscCmd = new SqlCommand("DELETE FROM MiscExpenses WHERE TripID = @TripID", connection, transaction);
                        deleteMiscCmd.Parameters.AddWithValue("@TripID", id);
                        await deleteMiscCmd.ExecuteNonQueryAsync();

                        var deleteDieselCmd = new SqlCommand("DELETE FROM DieselEntries WHERE TripID = @TripID", connection, transaction);
                        deleteDieselCmd.Parameters.AddWithValue("@TripID", id);
                        await deleteDieselCmd.ExecuteNonQueryAsync();

                        var deleteOtherCmd = new SqlCommand("DELETE FROM OtherCharges WHERE TripID = @TripID", connection, transaction);
                        deleteOtherCmd.Parameters.AddWithValue("@TripID", id);
                        await deleteOtherCmd.ExecuteNonQueryAsync();

                        // Re-insert miscellaneous expenses
                        if (payload.MiscExpenses != null && payload.MiscExpenses.Any())
                        {
                            var miscExpensesTable = new DataTable();
                            miscExpensesTable.Columns.Add("TripID", typeof(int));
                            miscExpensesTable.Columns.Add("ExpenseName", typeof(string));
                            miscExpensesTable.Columns.Add("Amount", typeof(decimal));
                            miscExpensesTable.Columns.Add("IsSpecial", typeof(bool));
                            foreach (var expense in payload.MiscExpenses)
                            {
                                miscExpensesTable.Rows.Add(id, expense.Name, expense.Amount, expense.IsSpecial);
                            }
                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "MiscExpenses";
                                bulkCopy.ColumnMappings.Add("TripID", "TripID");
                                bulkCopy.ColumnMappings.Add("ExpenseName", "ExpenseName");
                                bulkCopy.ColumnMappings.Add("Amount", "Amount");
                                bulkCopy.ColumnMappings.Add("IsSpecial", "IsSpecial");
                                await bulkCopy.WriteToServerAsync(miscExpensesTable);
                            }
                        }

                        // UPDATED: Re-insert diesel entries with IsPaid column
                        if (payload.DieselEntries != null && payload.DieselEntries.Any())
                        {
                            var dieselEntriesTable = new DataTable();
                            dieselEntriesTable.Columns.Add("TripID", typeof(int));
                            dieselEntriesTable.Columns.Add("Liters", typeof(decimal));
                            dieselEntriesTable.Columns.Add("Rate", typeof(decimal));
                            dieselEntriesTable.Columns.Add("IsPaid", typeof(bool));
                            foreach (var entry in payload.DieselEntries)
                            {
                                dieselEntriesTable.Rows.Add(id, entry.Ltr, entry.Rate, entry.IsPaid);
                            }
                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "DieselEntries";
                                bulkCopy.ColumnMappings.Add("TripID", "TripID");
                                bulkCopy.ColumnMappings.Add("Liters", "Liters");
                                bulkCopy.ColumnMappings.Add("Rate", "Rate");
                                bulkCopy.ColumnMappings.Add("IsPaid", "IsPaid");
                                await bulkCopy.WriteToServerAsync(dieselEntriesTable);
                            }
                        }

                        // Re-insert other charges
                        if (payload.OtherCharges != null && payload.OtherCharges.Any())
                        {
                            var otherChargesTable = new DataTable();
                            otherChargesTable.Columns.Add("TripID", typeof(int));
                            otherChargesTable.Columns.Add("ChargeName", typeof(string));
                            otherChargesTable.Columns.Add("Amount", typeof(decimal));
                            foreach (var charge in payload.OtherCharges)
                            {
                                otherChargesTable.Rows.Add(id, charge.Name, charge.Amount);
                            }
                            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                            {
                                bulkCopy.DestinationTableName = "OtherCharges";
                                bulkCopy.ColumnMappings.Add("TripID", "TripID");
                                bulkCopy.ColumnMappings.Add("ChargeName", "ChargeName");
                                bulkCopy.ColumnMappings.Add("Amount", "Amount");
                                await bulkCopy.WriteToServerAsync(otherChargesTable);
                            }
                        }

                        await transaction.CommitAsync();
                        return Ok(new { message = "Trip updated successfully" });
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(500, $"An error occurred while updating the trip: {ex.Message}");
                    }
                }
            }
        }
    }
}