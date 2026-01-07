namespace ExpenseTracker.Api.Models
{
    // This class matches the JSON payload from the frontend
    public class TripPayload
    {
        public HeaderData HeaderData { get; set; }
        public List<MiscExpense> MiscExpenses { get; set; }
        public List<DieselEntry> DieselEntries { get; set; }
        public List<OtherCharge> OtherCharges { get; set; }
        public decimal FareKarachi { get; set; }
        public decimal FareReturn { get; set; }
        // NEW: Properties for the fare checkboxes
        public bool IsGoFareReceived { get; set; }
        public bool IsReturnFareReceived { get; set; }
    }

    public class HeaderData
    {
        public string TripName { get; set; }
        public string ReturnTripName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal InitialAmount { get; set; }
        public int DriverID { get; set; }
        public int VehicleID { get; set; }
    }

    public class MiscExpense
    {
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public bool IsSpecial { get; set; }
    }

    public class DieselEntry
    {
        public decimal Ltr { get; set; }
        public decimal Rate { get; set; }
        // NEW: Property for the diesel checkbox
        public bool IsPaid { get; set; }
    }

    public class OtherCharge
    {
        public string Name { get; set; }
        public decimal Amount { get; set; }
    }
}

