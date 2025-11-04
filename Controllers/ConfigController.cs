using System.Threading.Tasks;
using GuanHeBridgeMonitor.Models;
using GuanHeBridgeMonitor.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GuanHeBridgeMonitor.Controllers
{
    [ApiController]
    [Route("api/config")]
    public class ConfigController : ControllerBase
    {
        private readonly IConfigService _svc;
        public ConfigController(IConfigService svc) => _svc = svc;

        [HttpGet("cameras")]
        public async Task<ActionResult<CameraConfig>> GetCameras()
            => Ok(await _svc.GetCamerasAsync());

        [HttpPost("cameras")]
        public async Task<ActionResult<CameraConfig>> SaveCameras([FromBody] CameraConfig cfg)
            => Ok(await _svc.SaveCamerasAsync(cfg));
    }
}
