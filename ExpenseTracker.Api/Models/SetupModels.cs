namespace ExpenseTracker.Api.Models
{
    public class Driver
    {
        public int DriverID { get; set; }
        public string Name { get; set; }
        public string? LicenseNumber { get; set; }
        public string? ContactNumber { get; set; }
        public string? Address { get; set; }
    }

    public class Vehicle
    {
        public int VehicleID { get; set; }
        public string RegistrationNumber { get; set; }
       
    }
}
