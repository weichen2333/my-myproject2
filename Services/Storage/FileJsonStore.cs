using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace GuanHeBridgeMonitor.Services.Storage
{
    /// <summary>
    /// 线程安全的简易 JSON 文件存取封装。
    /// </summary>
    public class FileJsonStore<T> where T : class, new()
    {
        private readonly string _filePath;
        private readonly JsonSerializerOptions _opts;
        private readonly SemaphoreSlim _mutex = new(1, 1);

        public FileJsonStore(string baseDirectory, string fileName)
        {
            Directory.CreateDirectory(baseDirectory);
            _filePath = Path.Combine(baseDirectory, fileName);
            _opts = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
        }

        public async Task<T> LoadAsync()
        {
            await _mutex.WaitAsync();
            try
            {
                if (!File.Exists(_filePath))
                    return new T();

                await using var fs = File.Open(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                var data = await JsonSerializer.DeserializeAsync<T>(fs, _opts);
                return data ?? new T();
            }
            finally
            {
                _mutex.Release();
            }
        }

        public async Task SaveAsync(T data)
        {
            await _mutex.WaitAsync();
            try
            {
                var tmp = _filePath + ".tmp";
                await using (var fs = File.Open(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await JsonSerializer.SerializeAsync(fs, data, _opts);
                }
                if (File.Exists(_filePath))
                    File.Replace(tmp, _filePath, _filePath + ".bak", true);
                else
                    File.Move(tmp, _filePath);
            }
            finally
            {
                _mutex.Release();
            }
        }

        // ✅ 兼容旧调用（你项目的 FileConfigService 还在用 ReadAsync / WriteAsync）
        public Task<T> ReadAsync() => LoadAsync();
        public Task WriteAsync(T data) => SaveAsync(data);
    }
}
