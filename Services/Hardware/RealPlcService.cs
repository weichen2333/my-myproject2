using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using ActUtlTypeLib;
using GuanHeBridgeMonitor.Models;
using GuanHeBridgeMonitor.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GuanHeBridgeMonitor.Services.Hardware
{
    /// <summary>
    /// 真实 PLC 服务（容错启动 + 懒加载重连）
    /// - 站点可在 PLC 未连接时正常启动
    /// - 每次 I/O 会按 2s 节流尝试重连
    /// - 业务映射：
    ///   * 启动/停止：M3000（1/0）
    ///   * 前进/后退：M3002（1/0）
    ///   * 车辆状态 / BMS：暂统一由 D300 读取（等地址表再细分）
    /// </summary>
    public sealed class RealPlcService : IPlcService, IBmsService, IDisposable
    {
        private readonly ILogger<RealPlcService> _logger;
        private readonly IConfiguration _cfg;

        private ActUtlType? _plc;
        private readonly SemaphoreSlim _io = new(1, 1);

        private readonly int _lsn;
        private bool _opened;
        private DateTime _lastOpenAttemptUtc = DateTime.MinValue;

        public RealPlcService(ILogger<RealPlcService> logger, IConfiguration cfg)
        {
            _logger = logger;
            _cfg = cfg;
            _lsn = _cfg.GetValue<int?>("Plc:LogicalStationNumber") ?? 1;

            // 尝试打开，但失败不抛，保证站点正常启动
            TryOpen();
        }

        public bool IsConnected => _opened;

        public async Task<bool> TryReconnectAsync()
        {
            if (_opened) return true;
            if ((DateTime.UtcNow - _lastOpenAttemptUtc).TotalSeconds < 2) return false;

            await _io.WaitAsync();
            try
            {
                if (_opened) return true;
                return TryOpen();
            }
            finally { _io.Release(); }
        }

        public async Task<bool> SendVehicleControlCommand(int vehicleId, string command)
        {
            string register;
            int value;
            switch (command?.Trim())
            {
                case "Start": register = "M399"; value = 1; break;
                case "Stop": register = "M399"; value = 0; break;
                case "Forward": register = "M399"; value = 1; break;
                case "Reverse": register = "M399"; value = 0; break;
                default:
                    _logger.LogWarning("未识别的命令: {cmd}", command);
                    return false;
            }

            if (!await TryReconnectAsync()) return false;

            // 本地函数：写入 + ACK
            async Task<bool> WriteWithAckAsync(string dev, int val, int timeoutMs, int pollMs)
            {
                if (!await SetDevice(dev, val)) return false;
                var expected = val != 0;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < timeoutMs)
                {
                    var bit = await ReadBitRegisterAsync(dev);
                    if (bit.HasValue && bit.Value == expected) return true;
                    await Task.Delay(pollMs);
                }
                _logger.LogWarning("写入 {dev}={val} 超时未确认", dev, val);
                return false;
            }

            return await WriteWithAckAsync(register, value, 1500, 100);
        }

        public async Task<bool> SendCommandAsync(string register, int value)
        {
            if (!await TryReconnectAsync()) return false;
            return await SetDevice(register, value);
        }

        public async Task<int?> ReadIntRegisterAsync(string register)
        {
            if (!await TryReconnectAsync()) return null;
            var (ok, v) = await TryGetDevice(register);
            return ok ? v : (int?)null;
        }

        public async Task<bool?> ReadBitRegisterAsync(string register)
        {
            var v = await ReadIntRegisterAsync(register);
            return v.HasValue ? v.Value != 0 : (bool?)null;
        }

        // === 状态（暂从 D300 读，未连则 NaN）===
        public async Task<VehicleStatus> GetVehicleStatusAsync(int vehicleId)
        {
            var v = await ReadAsDouble("M399");
            return new VehicleStatus
            {
                Speed = v,
                Voltage = v,
                Current = v,
                Noise = v,
                RunTimeHours = v,
                BatteryPercent = v
            };
        }

        public async Task<BatteryStatus> GetBatteryStatusAsync(int vehicleId)
        {
            var v = await ReadAsDouble("M399");
            return new BatteryStatus
            {
                BatteryPercent = v,
                WorkTimeHours = v,
                Voltage = v,
                Current = v,
                Temperature = v
            };
        }

        public async Task<IEnumerable<VehicleOverview>> GetAllVehicleOverviewsAsync()
        {
            var v = await ReadAsDouble("M399");
            return new[] { new VehicleOverview { VehicleId = 1, Online = _opened, Speed = v, BatteryPercent = v } };
        }

        public async Task<IEnumerable<CameraInfo>> GetCameraInfosAsync()
        {
            await Task.Yield();
            return new[]
            {
                new CameraInfo { CameraId = 1, Online = true },
                new CameraInfo { CameraId = 2, Online = true },
                new CameraInfo { CameraId = 3, Online = true },
                new CameraInfo { CameraId = 4, Online = true }
            };
        }

        private bool TryOpen()
        {
            try
            {
                _plc ??= new ActUtlType { ActLogicalStationNumber = _lsn };
                var rc = _plc.Open();
                _lastOpenAttemptUtc = DateTime.UtcNow;

                if (rc == 0)
                {
                    _opened = true;
                    _logger.LogInformation("PLC 已连接（LSN={lsn}）", _lsn);
                    return true;
                }
                _opened = false;
                _logger.LogWarning("PLC 打开失败（LSN={lsn}）: rc={rc}", _lsn, rc);
                return false;
            }
            catch (Exception ex)
            {
                _opened = false;
                _lastOpenAttemptUtc = DateTime.UtcNow;
                _logger.LogError(ex, "PLC 打开异常（LSN={lsn}）", _lsn);
                return false;
            }
        }

        private async Task<bool> SetDevice(string device, int value)
        {
            if (!_opened || _plc is null) return false;
            await _io.WaitAsync();
            try
            {
                var rc = _plc.SetDevice(device, value);
                if (rc != 0)
                {
                    _logger.LogWarning("SetDevice 失败: {dev}={val}, rc={rc}", device, value, rc);
                    if (IsComError(rc)) _opened = false;
                    return false;
                }
                return true;
            }
            finally { _io.Release(); }
        }

        private async Task<(bool ok, int value)> TryGetDevice(string device)
        {
            if (!_opened || _plc is null) return (false, 0);
            await _io.WaitAsync();
            try
            {
                var rc = _plc.GetDevice(device, out var v);
                if (rc != 0)
                {
                    _logger.LogWarning("GetDevice 失败: {dev}, rc={rc}", device, rc);
                    if (IsComError(rc)) _opened = false;
                    return (false, 0);
                }
                return (true, v);
            }
            finally { _io.Release(); }
        }

        private async Task<double> ReadAsDouble(string dev)
        {
            var v = await ReadIntRegisterAsync(dev);
            return v.HasValue ? v.Value : double.NaN;
        }

        private static bool IsComError(int rc) => rc != 0;

        public void Dispose()
        {
            try
            {
                if (_plc is not null)
                {
                    try { if (_opened) _plc.Close(); } catch { }
                    try
                    {
                        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                            Marshal.FinalReleaseComObject(_plc);
                    }
                    catch { }
                }
            }
            catch { }
            finally
            {
                _opened = false;
                try { _io.Dispose(); } catch { }
            }
        }
    }
}
