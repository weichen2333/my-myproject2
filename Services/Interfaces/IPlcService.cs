using GuanHeBridgeMonitor.Models;

namespace GuanHeBridgeMonitor.Services.Interfaces
{
    public interface IPlcService
    {
        // 真实连接状态（只读）
        bool IsConnected { get; }

        // 若未连接，尝试立即重连；返回当前是否已连接
        Task<bool> TryReconnectAsync();

        Task<bool> SendVehicleControlCommand(int vehicleId, string command);
        Task<bool> SendCommandAsync(string register, int value);
        Task<int?> ReadIntRegisterAsync(string register);
        Task<bool?> ReadBitRegisterAsync(string register);

        Task<VehicleStatus> GetVehicleStatusAsync(int vehicleId);
        Task<BatteryStatus> GetBatteryStatusAsync(int vehicleId);

        Task<IEnumerable<VehicleOverview>> GetAllVehicleOverviewsAsync();
        Task<IEnumerable<CameraInfo>> GetCameraInfosAsync();
    }
}
