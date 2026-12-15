using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.shared.Constants.Http;
using kho.be.shared.Constants.Storage;

namespace kho.be.infrastructure.external.Storage.Implements
{
    public class SampleFileExternal : ISampleFileExternal
    {
        private static readonly Lazy<byte[]> SigningSampleContent = new(() => ReadResource(StorageConst.SIGNING_SAMPLE_FILE_NAME));

        public ExportFileDto ReadSigningSampleFile()
        {
            return new ExportFileDto
            {
                FileName = StorageConst.SIGNING_SAMPLE_FILE_NAME,
                ContentType = HttpConst.CONTENT_TYPE_PDF,
                Content = SigningSampleContent.Value,
            };
        }

        private static byte[] ReadResource(string fileName)
        {
            var resourceName = $"{StorageConst.EMBEDDED_FILES_NAMESPACE}.{fileName}";
            using var stream = typeof(SampleFileExternal).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException(resourceName);
            using var content = new MemoryStream();
            stream.CopyTo(content);
            return content.ToArray();
        }
    }
}
