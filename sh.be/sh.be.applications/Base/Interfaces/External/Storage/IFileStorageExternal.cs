namespace sh.be.applications.Base.Interfaces.External.Storage
{
    public interface IFileStorageExternal
    {
        Task<string> UploadAsync(Stream content, string objectKey, string contentType);
        Task UploadPrivateAsync(Stream content, string objectKey, string contentType, CancellationToken cancellationToken = default);
        Task<byte[]> DownloadAsync(string objectKey, CancellationToken cancellationToken = default);
        Task DownloadToAsync(string objectKey, Stream destination, CancellationToken cancellationToken = default);
        string GetTemporaryUrl(string objectKey, string fileName, TimeSpan lifetime);
        string? TryGetObjectKey(string fileUrl);
        Task DeleteAsync(string objectKey);
        Task DeleteByPrefixAsync(string objectKeyPrefix);
    }
}
