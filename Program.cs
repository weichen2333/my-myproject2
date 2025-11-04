using GuanHeBridgeMonitor.Hubs;
using GuanHeBridgeMonitor.Services.Hardware;
using GuanHeBridgeMonitor.Services.Interfaces;
using GuanHeBridgeMonitor.Workers;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;

// 文件持久化
using GuanHeBridgeMonitor.Services.Storage;
using GuanHeBridgeMonitor.Models; // CameraConfig 等模型

var builder = WebApplication.CreateBuilder(args);

// 基础服务
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .SetIsOriginAllowed(_ => true)
              .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 真实 PLC 服务
builder.Services.AddSingleton<RealPlcService>();
builder.Services.AddSingleton<IPlcService>(sp => sp.GetRequiredService<RealPlcService>());
builder.Services.AddSingleton<IBmsService>(sp => sp.GetRequiredService<RealPlcService>());

// 后台轮询
builder.Services.AddHostedService<PlcPollingWorker>();

// ===== 文件持久化（./data） =====
var dataRoot = Path.Combine(AppContext.BaseDirectory, "data");
Directory.CreateDirectory(dataRoot);

// 桥梁仓库：将 BridgeStoreData 序列化到 bridges.json
builder.Services.AddSingleton<FileJsonStore<BridgesData>>(
    _ => new FileJsonStore<BridgesData>(dataRoot, "bridges.json"));
builder.Services.AddSingleton<IBridgeRepository, FileBridgeRepository>();

// 摄像头配置：将 CameraConfig 序列化到 cameras.json
// 通过 IConfigService（FileConfigService）对外提供读写
builder.Services.AddSingleton<FileJsonStore<CameraConfig>>(
    _ => new FileJsonStore<CameraConfig>(dataRoot, "cameras.json"));
builder.Services.AddSingleton<IConfigService, FileConfigService>();

var app = builder.Build();

// 开发 Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseCors("AllowAll");

// 静态文件 & HLS
app.UseDefaultFiles();

var provider = new FileExtensionContentTypeProvider();
provider.Mappings[".m3u8"] = "application/vnd.apple.mpegurl";
provider.Mappings[".ts"] = "video/mp2t";

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = provider,
    OnPrepareResponse = ctx =>
    {
        var p = ctx.File.PhysicalPath?.ToLowerInvariant();
        if (p is null) return;

        if (p.EndsWith(".m3u8"))
        {
            ctx.Context.Response.Headers[HeaderNames.CacheControl] = "no-store, no-cache, must-revalidate, proxy-revalidate";
            ctx.Context.Response.Headers[HeaderNames.Pragma] = "no-cache";
            ctx.Context.Response.Headers[HeaderNames.Expires] = "0";
        }
        else if (p.EndsWith(".ts"))
        {
            ctx.Context.Response.Headers[HeaderNames.CacheControl] = "public, max-age=30";
        }
    }
});

// 外部 HLS 目录映射到 /streams
var hlsRoot = builder.Configuration["Hls:Root"];
if (!string.IsNullOrWhiteSpace(hlsRoot) && Directory.Exists(hlsRoot))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(hlsRoot),
        RequestPath = "/streams",
        ContentTypeProvider = provider
    });
}

app.UseAuthorization();

app.MapControllers();
app.MapHub<BridgeMonitorHub>("/bridgeMonitorHub");

// SPA 刷新回退
app.MapFallback(context =>
{
    var path = context.Request.Path.Value ?? string.Empty;
    if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/bridgeMonitorHub", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/streams", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = 404;
        return Task.CompletedTask;
    }

    var indexPath = Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "index.html");
    context.Response.ContentType = "text/html; charset=utf-8";
    return context.Response.SendFileAsync(indexPath);
});

app.Run();
