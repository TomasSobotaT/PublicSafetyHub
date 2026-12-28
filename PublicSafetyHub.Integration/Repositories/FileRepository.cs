using PublicSafetyHub.Integration.Repositories.Interfaces;

namespace PublicSafetyHub.Integration.Repositories;

public class FileRepository : IFileRepository
{
    private const string WebRootFolder = "wwwroot";
    private const string ImagesUrlPrefix = "/images/";

    public async Task<string> SaveImageAsync(string relativePath, byte[] content)
    {
        var normalizedRelativePath = relativePath.TrimStart('/').Replace('\\', '/');
        var imageUrl = $"{ImagesUrlPrefix}{normalizedRelativePath}";
        var filePath = Path.Combine(WebRootFolder, imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllBytesAsync(filePath, content);

        return imageUrl;
    }
}
