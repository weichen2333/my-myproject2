using System.Collections.Generic;
using System.Threading.Tasks;
using GuanHeBridgeMonitor.Models;
using GuanHeBridgeMonitor.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GuanHeBridgeMonitor.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BridgesController : ControllerBase
    {
        private readonly IBridgeRepository _repo;
        public BridgesController(IBridgeRepository repo) => _repo = repo;

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<BridgeDto>>> GetAll()
            => Ok(await _repo.GetAllAsync());

        [HttpPost]
        public async Task<ActionResult<BridgeDto>> Create([FromBody] BridgeDto m)
        {
            var created = await _repo.CreateAsync(m);
            return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<BridgeDto>> Update([FromRoute] int id, [FromBody] BridgeDto m)
        {
            var updated = await _repo.UpdateAsync(id, m);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var ok = await _repo.DeleteAsync(id);
            return ok ? NoContent() : NotFound();
        }
    }
}
