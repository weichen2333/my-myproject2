using GuanHeBridgeMonitor.Hubs;
using GuanHeBridgeMonitor.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace GuanHeBridgeMonitor.Workers
{
    public class PlcPollingWorker : BackgroundService
    {
        private readonly ILogger<PlcPollingWorker> _logger;
        private readonly IPlcService _plc;
        private readonly IHubContext<BridgeMonitorHub> _hub;

        public PlcPollingWorker(ILogger<PlcPollingWorker> logger, IPlcService plc, IHubContext<BridgeMonitorHub> hub)
        {
            _logger = logger;
            _plc = plc;
            _hub = hub;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("PlcPollingWorker started");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var vs = await _plc.GetVehicleStatusAsync(1);
                    var bs = await _plc.GetBatteryStatusAsync(1);

                    await _hub.Clients.All.SendAsync("ReceiveVehicleStatus", vs, cancellationToken: stoppingToken);
                    await _hub.Clients.All.SendAsync("ReceiveBatteryStatus", bs, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Polling error");
                }

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
