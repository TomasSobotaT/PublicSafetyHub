namespace PublicSafetyHub.Integration.Repositories.Interfaces;

public interface IFileRepository
{
    Task<string> SaveImageAsync(string relativePath, byte[] content);
}
