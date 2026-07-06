using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OFile.Core;
using System.Windows;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace OFile.Desktop;

public partial class App : Application
{
    public static WebApplication? WebApp { get; private set; }
    public static FileService? FileService { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var filesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OFile");
        FileService = new FileService(filesPath);

        var builder = WebApplication.CreateBuilder(new string[] { "--urls=http://0.0.0.0:5000" });

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        builder.Services.AddSingleton(FileService);

        var app = builder.Build();

        app.UseCors("AllowAll");

        var exeDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? "";
        var wwwrootPath = Path.Combine(exeDir, "..", "..", "..", "..", "OFile.Server", "wwwroot");
        wwwrootPath = Path.GetFullPath(wwwrootPath);
        
        var fileProvider = new PhysicalFileProvider(wwwrootPath);
        
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = fileProvider,
            RequestPath = ""
        });

        app.MapGet("/", () => 
        {
            return Results.File(Path.Combine(wwwrootPath, "index.html"), "text/html");
        });

        app.MapGet("/api/files", (FileService fs) => Results.Ok(fs.GetFiles()));

        app.MapPost("/api/files", async (HttpRequest request, FileService fs) =>
        {
            if (!request.HasFormContentType)
                return Results.BadRequest("Invalid content type");

            var form = await request.ReadFormAsync();
            var file = form.Files.FirstOrDefault();

            if (file == null || file.Length == 0)
                return Results.BadRequest("No file uploaded");

            await fs.UploadFileAsync(file.OpenReadStream(), file.FileName);
            return Results.Ok();
        });

        app.MapGet("/api/files/download/{fileName}", async (string fileName, FileService fs) =>
        {
            try
            {
                var stream = await fs.DownloadFileAsync(fileName);
                return Results.File(stream, "application/octet-stream", fileName);
            }
            catch (FileNotFoundException)
            {
                return Results.NotFound("File not found");
            }
        });

        app.MapDelete("/api/files/{fileName}", (string fileName, FileService fs) =>
        {
            if (!fs.FileExists(fileName))
                return Results.NotFound("File not found");

            fs.DeleteFile(fileName);
            return Results.Ok();
        });

        app.MapGet("/api/ip-addresses", () =>
        {
            var ipAddresses = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                .Where(nic => nic.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
                .Where(ip => ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .Select(ip => $"http://{ip.Address}:5000")
                .ToList();

            return Results.Ok(ipAddresses);
        });

        app.MapFallbackToFile("index.html");

        await app.StartAsync();
        WebApp = app;
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (WebApp != null)
        {
            await WebApp.StopAsync();
        }
        base.OnExit(e);
    }
}
