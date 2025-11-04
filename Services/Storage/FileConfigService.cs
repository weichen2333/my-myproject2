using System.Threading.Tasks;
using GuanHeBridgeMonitor.Models;
using GuanHeBridgeMonitor.Services.Interfaces;

namespace GuanHeBridgeMonitor.Services.Storage
{
    public sealed class FileConfigService : IConfigService
    {
        private readonly FileJsonStore<CameraConfig> _cams;

        public FileConfigService(FileJsonStore<CameraConfig> cams)
        {
            _cams = cams;
        }

        public Task<CameraConfig> GetCamerasAsync() => _cams.ReadAsync();

        public async Task<CameraConfig> SaveCamerasAsync(CameraConfig cfg)
        {
            // 兜底：确保 SourceType 有值
            foreach (var c in cfg.Cameras)
            {
                if (string.IsNullOrWhiteSpace(c.SourceType))
                    c.SourceType = "hls";
            }
            await _cams.WriteAsync(cfg);
            return cfg;
        }
    }
}
