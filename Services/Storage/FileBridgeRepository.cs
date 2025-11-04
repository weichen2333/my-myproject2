// Services/Storage/FileBridgeRepository.cs
using GuanHeBridgeMonitor.Models;
using GuanHeBridgeMonitor.Services.Interfaces;

namespace GuanHeBridgeMonitor.Services.Storage
{
    /// <summary>基于 JSON 文件的桥梁仓库，实现 IBridgeRepository（BridgeDto）</summary>
    public sealed class FileBridgeRepository : IBridgeRepository
    {
        private readonly FileJsonStore<BridgesData> _store;

        public FileBridgeRepository(FileJsonStore<BridgesData> store)
            => _store = store;

        public async Task<IReadOnlyList<BridgeDto>> GetAllAsync()
        {
            var db = await _store.LoadAsync();
            return db.Items.OrderBy(i => i.Id).ToList();
        }

        public async Task<BridgeDto> CreateAsync(BridgeDto model)
        {
            var db = await _store.LoadAsync();

            var m = new BridgeDto
            {
                Id = db.NextId++,
                Name = model.Name?.Trim(),
                Province = model.Province?.Trim(),
                City = model.City?.Trim(),
                PosX = model.PosX,
                PosY = model.PosY
            };

            db.Items.Add(m);
            await _store.SaveAsync(db);
            return m;
        }

        public async Task<BridgeDto?> UpdateAsync(int id, BridgeDto model)
        {
            var db = await _store.LoadAsync();
            var found = db.Items.FirstOrDefault(x => x.Id == id);
            if (found is null) return null;

            found.Name = model.Name?.Trim();
            found.Province = model.Province?.Trim();
            found.City = model.City?.Trim();
            found.PosX = model.PosX;
            found.PosY = model.PosY;

            await _store.SaveAsync(db);
            return found;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var db = await _store.LoadAsync();
            var removed = db.Items.RemoveAll(x => x.Id == id) > 0;
            if (removed) await _store.SaveAsync(db);
            return removed;
        }
    }
}
