namespace Escape_room.Services
{
    // Saves, reads and deletes pictures. Every picture is re-encoded to WebP before it's stored.
    public interface IImageStorageService
    {
        Task<(string? Name, string? Error)> SaveAsync(IFormFile file);
        Task<(string? Name, string? Error)> SaveAsync(byte[] raw);
        Task<byte[]?> GetAsync(string? name);
        Task DeleteAsync(string? name);
        Task DeleteAsync(IEnumerable<string?> names);
    }
}
