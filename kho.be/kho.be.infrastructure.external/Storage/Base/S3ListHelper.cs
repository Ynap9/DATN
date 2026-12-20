using Amazon.S3;
using Amazon.S3.Model;
using kho.be.applications.Base.Interfaces.External.Storage;
using System.Runtime.CompilerServices;

namespace kho.be.infrastructure.external.Storage.Base
{
    public static class S3ListHelper
    {
        // Liệt kê theo trang ListObjectsV2; mốc so theo LastModified UTC của object
        public static async IAsyncEnumerable<StorageObjectInfo> ListAsync(IAmazonS3 client, string bucket, string? prefix, DateTime? modifiedAfterUtc,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            string? continuationToken = null;
            do
            {
                var page = await client.ListObjectsV2Async(new ListObjectsV2Request
                {
                    BucketName = bucket,
                    Prefix = String.IsNullOrEmpty(prefix) ? null : prefix,
                    ContinuationToken = continuationToken,
                }, cancellationToken);
                foreach (var item in page.S3Objects ?? [])
                {
                    var modified = (item.LastModified ?? DateTime.MinValue).ToUniversalTime();
                    if (modifiedAfterUtc == null || modified > modifiedAfterUtc.Value)
                    {
                        yield return new StorageObjectInfo(item.Key, item.Size ?? 0, modified);
                    }
                }
                continuationToken = page.IsTruncated == true ? page.NextContinuationToken : null;
            }
            while (continuationToken != null);
        }
    }
}
