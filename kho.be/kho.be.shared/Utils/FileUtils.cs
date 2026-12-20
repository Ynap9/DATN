namespace kho.be.shared.Utils
{
    public static class FileUtils
    {
        // Kiểm chữ ký đầu tệp vì đuôi tệp do người gửi đặt; đọc xong thì đóng stream
        public static async Task<bool> HasSignatureAsync(Stream stream, byte[] signature)
        {
            await using (stream)
            {
                var buffer = new byte[signature.Length];
                var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false);
                return read == buffer.Length && buffer.SequenceEqual(signature);
            }
        }
    }
}
