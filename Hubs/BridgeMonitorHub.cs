using GuanHeBridgeMonitor.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace GuanHeBridgeMonitor.Hubs
{
    public class BridgeMonitorHub : Hub
    {
        private readonly IPlcService _plc;

        public BridgeMonitorHub(IPlcService plc)
        {
            _plc = plc;
        }

        public async Task SendVehicleCommand(int vehicleId, string command)
        {
            // 保证连接
            var okOpen = await _plc.TryReconnectAsync();
            if (!okOpen)
            {
                await Clients.Caller.SendAsync("PlcLink", new { connected = false });
                await Clients.Caller.SendAsync("CommandResult", new { success = false, command, message = "PLC 未连接" });
                return;
            }

            bool ok = await _plc.SendVehicleControlCommand(vehicleId, command);
            await Clients.Caller.SendAsync("PlcLink", new { connected = _plc.IsConnected });
            await Clients.Caller.SendAsync("CommandResult", new { success = ok, command, message = ok ? "命令已执行" : "命令失败" });
        }

        public async Task RequestSnapshot(int vehicleId)
        {
            var okOpen = await _plc.TryReconnectAsync();
            if (!okOpen)
            {
                await Clients.Caller.SendAsync("PlcLink", new { connected = false });
                await Clients.Caller.SendAsync("CommandResult", new { success = false, command = "RequestSnapshot", message = "PLC 未连接，无法刷新" });
                return;
            }

            var vs = await _plc.GetVehicleStatusAsync(vehicleId);
            var bs = await _plc.GetBatteryStatusAsync(vehicleId);

            await Clients.Caller.SendAsync("ReceiveVehicleStatus", vs);
            await Clients.Caller.SendAsync("ReceiveBatteryStatus", bs);
            await Clients.Caller.SendAsync("PlcLink", new { connected = _plc.IsConnected });
            await Clients.Caller.SendAsync("CommandResult", new { success = true, command = "RequestSnapshot", message = "已刷新" });
        }
    }
}
