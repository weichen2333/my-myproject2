namespace GuanHeBridgeMonitor.Models
{
    public class VehicleOverview
    {
        public int VehicleId { get; set; }
        public bool Online { get; set; }
        public double? Speed { get; set; }
        public double? BatteryPercent { get; set; }
    }
}
