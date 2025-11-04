namespace GuanHeBridgeMonitor.Models
{
    public sealed class BridgeDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Province { get; set; }
        public string? City { get; set; }
        public double PosX { get; set; }  // 0~100
        public double PosY { get; set; }  // 0~100
    }
}
