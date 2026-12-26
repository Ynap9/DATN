using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.Utilities.Collections;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.infrastructure.external.DigitalSignature.Implements;
using kho.be.infrastructure.external.Storage.Implements;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;

namespace kho.be.tests.Packaging
{
    public class PackageSealTests
    {
        private const string AIP_KEY = "goi.zip";
        private static readonly DateTime SealedTimeUtc = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(7)]
        public async Task EveryFileCanBeProvedFromOneTimestamp(int fileCount)
        {
            var hashes = Enumerable.Range(0, fileCount).Select(i => HashOf($"tệp {i}")).ToList();
            var timestamp = CreateTimestamp();
            var external = CreateSealExternal(timestamp, true);

            var seal = await external.CreateAsync(hashes, CancellationToken.None);

            Assert.Equal(hashes.Order(), external.FindSealedHashes(seal.Evidence).Order());
            Assert.Equal(new DateTime(2026, 1, 2, 10, 4, 5), seal.SealedDate);
            timestamp.Verify(t => t.RequestTokenForHashAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UntrustedTimestampProvesNothing()
        {
            var seal = await CreateSealExternal(CreateTimestamp(), true).CreateAsync([HashOf("a"), HashOf("b")], CancellationToken.None);

            Assert.Empty(CreateSealExternal(CreateTimestamp(), false).FindSealedHashes(seal.Evidence));
        }

        [Theory]
        [InlineData("không phải base64")]
        [InlineData("AAAA")]
        public void BrokenEvidenceProvesNothing(string evidence)
        {
            Assert.Empty(CreateSealExternal(CreateTimestamp(), true).FindSealedHashes(evidence));
        }

        [Fact]
        public async Task SealedPackageIsIntactUntilOneByteChanges()
        {
            var files = new Dictionary<string, byte[]>();
            var external = CreateArchiveExternal(files, CreateTimestamp());

            var built = await external.BuildAsync(CreatePackage(), AIP_KEY);
            var intact = await external.CheckAsync(AIP_KEY);
            files[AIP_KEY] = RewriteZip(files[AIP_KEY], (name, content) =>
            {
                if (name.EndsWith("/D2.pdf"))
                {
                    content[0] ^= 1;
                }
                return content;
            });
            var changed = await external.CheckAsync(AIP_KEY);

            Assert.Equal(new DateTime(2026, 1, 2, 10, 4, 5), built.SealedDate);
            Assert.Equal(built.Sha256, intact.Sha256);
            Assert.Empty(intact.SealErrors);
            Assert.NotEqual(built.Sha256, changed.Sha256);
            Assert.Equal([String.Format(PackageBuildConst.SEAL_FILE_CHANGED_FORMAT, "D2.pdf")], changed.SealErrors);
        }

        [Fact]
        public async Task RemovedFileBreaksSeal()
        {
            var files = new Dictionary<string, byte[]>();
            var external = CreateArchiveExternal(files, CreateTimestamp());
            await external.BuildAsync(CreatePackage(), AIP_KEY);

            files[AIP_KEY] = RewriteZip(files[AIP_KEY], (name, content) => name.EndsWith("/D2.pdf") ? null : content);
            var result = await external.CheckAsync(AIP_KEY);

            Assert.Equal([String.Format(PackageBuildConst.SEAL_FILE_MISSING_FORMAT, 1)], result.SealErrors);
        }

        [Fact]
        public async Task PackageIsStillBuiltWhenTimestampServerFails()
        {
            var files = new Dictionary<string, byte[]>();
            var timestamp = new Mock<ITimestampExternal>();
            timestamp.Setup(t => t.RequestTokenForHashAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTimestampFailed));
            var external = CreateArchiveExternal(files, timestamp);

            var built = await external.BuildAsync(CreatePackage(), AIP_KEY);

            Assert.Null(built.SealedDate);
            Assert.Equal([PackageBuildConst.SEAL_NOT_FOUND_MESSAGE], (await external.CheckAsync(AIP_KEY)).SealErrors);
        }

        [Fact]
        public async Task TruncatedPackageIsReportedInsteadOfThrowing()
        {
            var files = new Dictionary<string, byte[]> { [AIP_KEY] = [1, 2, 3] };

            var result = await CreateArchiveExternal(files, CreateTimestamp()).CheckAsync(AIP_KEY);

            Assert.Equal([PackageBuildConst.PACKAGE_UNREADABLE_MESSAGE], result.SealErrors);
        }

        private static string HashOf(string text)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }

        private static PackageArchiveDto CreatePackage()
        {
            var createdDate = new DateTime(2026, 1, 2);
            return new PackageArchiveDto
            {
                PackageType = PackageConst.AIP_HOSO,
                Objid = "urn:PTEST:uuid:11111111-1111-1111-1111-111111111111",
                PackageCode = "HS1",
                FondsCode = "PTEST",
                ArchiveCode = "LT",
                ArchiveName = "Lưu trữ",
                MetadataFilePrefix = "EAD",
                Metadata = [new PackageArchiveElementDto { ElementName = "title", Value = "Hồ sơ thử" }],
                Files = new[] { "D1", "D2", "D3" }.Select(docId => new PackageArchiveFileDto
                {
                    MetadataType = PackageSchemaConst.METADATA_TEXT,
                    DocKey = docId,
                    Extension = ".pdf",
                    MimeType = "application/pdf",
                    ObjectKey = docId,
                    Sha256 = HashOf(docId),
                    MetadataFilePrefix = "EAD_DOC_",
                    Metadata = [new PackageArchiveElementDto { ElementName = "docId", Value = docId }],
                }).ToList(),
                Events = [new PackageArchiveEventDto { EventType = "information package creation", EventDate = createdDate, AgentName = "Hệ thống", IsSuccess = true }],
                SealEvent = new PackageArchiveEventDto { EventType = PackageBuildConst.PREMIS_EVENT_SEAL, EventDate = createdDate, AgentName = "Hệ thống", IsSuccess = true },
            };
        }

        private static PackageSealExternal CreateSealExternal(Mock<ITimestampExternal> timestamp, bool isTrusted)
        {
            var validator = new Mock<ICertificateValidatorExternal>();
            validator.Setup(v => v.IsTrusted(It.IsAny<X509Certificate2>(), SealedTimeUtc)).Returns(isTrusted);
            return new PackageSealExternal(timestamp.Object, validator.Object, NullLogger<PackageSealExternal>.Instance);
        }

        // files giữ tệp nguồn sinh theo mã và gói đã tải lên
        private static PackageArchiveExternal CreateArchiveExternal(Dictionary<string, byte[]> files, Mock<ITimestampExternal> timestamp)
        {
            var storage = new Mock<IFileStorageExternal>();
            storage.Setup(s => s.DownloadToAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
                .Returns((string objectKey, Stream destination, CancellationToken token) =>
                    destination.WriteAsync(files.GetValueOrDefault(objectKey) ?? Encoding.UTF8.GetBytes(objectKey), token).AsTask());
            storage.Setup(s => s.UploadPrivateAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(async (Stream content, string objectKey, string _, CancellationToken token) =>
                {
                    using var copy = new MemoryStream();
                    await content.CopyToAsync(copy, token);
                    files[objectKey] = copy.ToArray();
                });
            return new PackageArchiveExternal(storage.Object, CreateSealExternal(timestamp, true),
                Options.Create(new PackagingSettings { SoftwareName = "Phần mềm thử", SoftwareVersion = "1.0.0" }), TimeProvider.System, NullLogger<PackageArchiveExternal>.Instance);
        }

        // change trả null là bỏ tệp khỏi gói
        private static byte[] RewriteZip(byte[] zipContent, Func<string, byte[], byte[]?> change)
        {
            using var output = new MemoryStream();
            using (var source = new ZipArchive(new MemoryStream(zipContent)))
            using (var target = new ZipArchive(output, ZipArchiveMode.Create, true))
            {
                foreach (var entry in source.Entries.Where(e => e.Name.Length > 0))
                {
                    using var content = new MemoryStream();
                    using (var stream = entry.Open())
                    {
                        stream.CopyTo(content);
                    }
                    if (change(entry.FullName.Replace('\\', '/'), content.ToArray()) is { } changed)
                    {
                        using var stream = target.CreateEntry(entry.FullName).Open();
                        stream.Write(changed);
                    }
                }
            }
            return output.ToArray();
        }

        // Máy chủ dấu thời gian giả: chứng thư tự ký có mục đích đóng dấu thời gian, giờ cố định
        private static Mock<ITimestampExternal> CreateTimestamp()
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=TSA thu", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.8")], true));
            using var certificate = request.CreateSelfSigned(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2035, 1, 1, 0, 0, 0, TimeSpan.Zero));
            var privateKey = DotNetUtilities.GetRsaKeyPair(key).Private;
            var bouncyCertificate = DotNetUtilities.FromX509Certificate(certificate);
            var timestamp = new Mock<ITimestampExternal>();
            timestamp.Setup(t => t.RequestTokenForHashAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((byte[] hash, CancellationToken _) =>
                {
                    var generator = new TimeStampTokenGenerator(privateKey, bouncyCertificate, TspAlgorithms.Sha256, "1.2.3");
                    generator.SetCertificates(CollectionUtilities.CreateStore([bouncyCertificate]));
                    var requestGenerator = new TimeStampRequestGenerator();
                    requestGenerator.SetCertReq(true);
                    return generator.Generate(requestGenerator.Generate(TspAlgorithms.Sha256, hash), BigInteger.One, SealedTimeUtc).GetEncoded();
                });
            timestamp.Setup(t => t.ReadTimeUtc(It.IsAny<byte[]>())).Returns(SealedTimeUtc);
            return timestamp;
        }
    }
}
