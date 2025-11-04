using GuanHeBridgeMonitor.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GuanHeBridgeMonitor.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VehicleControlController : ControllerBase
    {
        private readonly IPlcService _plc;
        private readonly ILogger<VehicleControlController> _logger;

        public VehicleControlController(IPlcService plc, ILogger<VehicleControlController> logger)
        {
            _plc = plc;
            _logger = logger;
        }

        [HttpPost("command")]
        public async Task<IActionResult> Command([FromBody] PlcWriteDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto?.Register))
                return BadRequest(new { message = "register 不能为空" });

            // 未连接则尝试重连
            if (!await _plc.TryReconnectAsync())
                return StatusCode(503, new { message = "PLC 未连接" });

            bool ok = await _plc.SendCommandAsync(dto.Register, dto.Value);
            return ok ? Ok(new { message = "写入成功" }) : StatusCode(500, new { message = "写入失败" });
        }

        [HttpGet("ping")]
        public async Task<IActionResult> Ping()
        {
            try
            {
                // 未连接则尝试重连
                if (!await _plc.TryReconnectAsync())
                    return StatusCode(503, new { ok = false, message = "PLC 未连接" });

                // 读一个已知寄存器作为连通性判据
                var v = await _plc.ReadIntRegisterAsync("D300");
                if (!v.HasValue)
                    return StatusCode(503, new { ok = false, message = "PLC 通道不可用（读取失败）" });

                return Ok(new { ok = true, message = "PLC 连接正常", sampleD300 = v.Value });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ping error");
                return StatusCode(500, new { ok = false, message = ex.Message });
            }
        }
    }

    public record PlcWriteDto(string Register, int Value);
}
