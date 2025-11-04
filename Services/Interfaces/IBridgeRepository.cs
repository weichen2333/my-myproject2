using System.Collections.Generic;
using System.Threading.Tasks;
using GuanHeBridgeMonitor.Models;

namespace GuanHeBridgeMonitor.Services.Interfaces
{
    public interface IBridgeRepository
    {
        Task<IReadOnlyList<BridgeDto>> GetAllAsync();
        Task<BridgeDto> CreateAsync(BridgeDto model);
        Task<BridgeDto?> UpdateAsync(int id, BridgeDto model);
        Task<bool> DeleteAsync(int id);
    }
}
