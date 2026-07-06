using OFile.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var filesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OFile");
builder.Services.AddSingleton<FileService>(sp => new FileService(filesPath));

var app = builder.Build();

app.UseCors("AllowAll");
app.UseStaticFiles();

app.MapGet("/api/files", (FileService fileService) => Results.Ok(fileService.GetFiles()));

app.MapPost("/api/files", async (HttpRequest request, FileService fileService) =>
{
    if (!request.HasFormContentType)
        return Results.BadRequest("Invalid content type");

    var form = await request.ReadFormAsync();
    var file = form.Files.FirstOrDefault();

    if (file == null || file.Length == 0)
        return Results.BadRequest("No file uploaded");

    await fileService.UploadFileAsync(file.OpenReadStream(), file.FileName);
    return Results.Ok();
});

app.MapGet("/api/files/download/{fileName}", async (string fileName, FileService fileService) =>
{
    try
    {
        var stream = await fileService.DownloadFileAsync(fileName);
        return Results.File(stream, "application/octet-stream", fileName);
    }
    catch (FileNotFoundException)
    {
        return Results.NotFound("File not found");
    }
});

app.MapDelete("/api/files/{fileName}", (string fileName, FileService fileService) =>
{
    if (!fileService.FileExists(fileName))
        return Results.NotFound("File not found");

    fileService.DeleteFile(fileName);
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

app.Run();
