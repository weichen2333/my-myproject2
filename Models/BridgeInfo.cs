namespace GuanHeBridgeMonitor.Models
{
    public class BridgeInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public string? Province { get; set; }
        public string? City { get; set; }
        public double PosX { get; set; }
        public double PosY { get; set; }
    }

    public class BridgeUpsert
    {
        public string Name { get; set; } = default!;
        public string? Province { get; set; }
        public string? City { get; set; }
        public double PosX { get; set; }
        public double PosY { get; set; }
    }
}
