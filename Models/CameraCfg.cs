using System.Collections.Generic;

namespace GuanHeBridgeMonitor.Models
{
    public sealed class CameraItem
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string SourceType { get; set; } = "hls"; // hls/file/usb/webrtc
        public string? Url { get; set; }
    }

    public sealed class CameraConfig
    {
        public List<CameraItem> Cameras { get; set; } = new();
    }
}
