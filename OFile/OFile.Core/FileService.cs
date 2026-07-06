namespace OFile.Core;

public class FileService
{
    private readonly string _basePath;

    public FileService(string basePath)
    {
        _basePath = basePath;
        EnsureDirectoryExists();
    }

    private void EnsureDirectoryExists()
    {
        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    public List<FileInfoDto> GetFiles()
    {
        EnsureDirectoryExists();
        var files = new List<FileInfoDto>();
        
        foreach (var filePath in Directory.GetFiles(_basePath))
        {
            var fileInfo = new FileInfo(filePath);
            files.Add(new FileInfoDto
            {
                Name = fileInfo.Name,
                Path = filePath,
                Size = fileInfo.Length,
                LastModified = fileInfo.LastWriteTime,
                Extension = fileInfo.Extension
            });
        }
        
        return files.OrderByDescending(f => f.LastModified).ToList();
    }

    public async Task UploadFileAsync(Stream stream, string fileName)
    {
        EnsureDirectoryExists();
        var filePath = Path.Combine(_basePath, fileName);
        
        using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await stream.CopyToAsync(fileStream);
    }

    public async Task<Stream> DownloadFileAsync(string fileName)
    {
        var filePath = Path.Combine(_basePath, fileName);
        
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("File not found", fileName);
        }
        
        return new FileStream(filePath, FileMode.Open, FileAccess.Read);
    }

    public void DeleteFile(string fileName)
    {
        var filePath = Path.Combine(_basePath, fileName);
        
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }

    public bool FileExists(string fileName)
    {
        var filePath = Path.Combine(_basePath, fileName);
        return File.Exists(filePath);
    }
}
