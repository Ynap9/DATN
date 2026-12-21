namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface ITimestampExternal
    {
        Task<byte[]> RequestTokenAsync(byte[] signature, CancellationToken cancellationToken);
        Task<byte[]> RequestTokenForHashAsync(byte[] sha256Hash, CancellationToken cancellationToken);
        DateTime? ReadTimeUtc(byte[] token);
    }
}
