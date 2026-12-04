namespace Escape_room.Services
{
    // Downloads a picture from a link an author pasted, safely (public https addresses only).
    public interface IRemoteImageService
    {
        Task<(byte[]? Bytes, string? Error)> FetchAsync(string url, CancellationToken ct);
    }
}
