namespace kho.be.applications.Base.Interfaces.Api
{
    public interface IRequestContext
    {
        string? UserId { get; }
        string? Source { get; }
        string? ContentType { get; }
        // Địa chỉ nguồn của request (sau proxy tin cậy là IP gốc); ngoài request (tác vụ nền) là null
        string? IpAddress { get; }
    }
}
