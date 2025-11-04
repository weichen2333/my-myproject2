using System.Threading.Tasks;
using GuanHeBridgeMonitor.Models;

namespace GuanHeBridgeMonitor.Services.Interfaces
{
    public interface IConfigService
    {
        Task<CameraConfig> GetCamerasAsync();
        Task<CameraConfig> SaveCamerasAsync(CameraConfig cfg);
    }
}
