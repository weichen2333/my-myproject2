using System.Collections.Generic;
using GuanHeBridgeMonitor.Models;

namespace GuanHeBridgeMonitor.Services.Storage
{
    /// <summary>
    /// 持久化根结构（必须 public，供 FileJsonStore 泛型使用）
    /// </summary>
    public sealed class BridgesData
    {
        public int NextId { get; set; } = 1;
        public List<BridgeDto> Items { get; set; } = new();
    }
}
