namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface IArchiveTimestampExternal
    {
        Task<byte[]> ApplyAsync(byte[] pdf, CancellationToken cancellationToken);
    }
}
