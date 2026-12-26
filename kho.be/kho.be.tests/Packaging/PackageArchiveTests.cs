using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.infrastructure.data.Persistence.Seeder;
using kho.be.infrastructure.external.Storage.Implements;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Settings;

namespace kho.be.tests.Packaging
{
    public class PackageArchiveTests
    {
        private static readonly XNamespace Premis = "http://www.loc.gov/premis/v3";
        private static readonly XNamespace Mets = "http://www.loc.gov/METS/";
        private static readonly XNamespace Xlink = "http://www.w3.org/1999/xlink";
        private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";
        private const string OBJID = "urn:PTEST:uuid:11111111-1111-1111-1111-111111111111";

        private static readonly string[] AipTextElements =
        [
            "docId", "arcDocCode", "maintenance", "typeName", "codeNumber", "codeNotation", "issuedDate", "organName", "subject", "language",
            "numberOfPage", "inforSign", "keyword", "mode", "confidenceLevel", "autograph", "format", "process", "riskRecovery",
            "riskRecoveryStatus", "description",
        ];

        [Theory]
        [InlineData(PackageConst.AIP_HOSO)]
        [InlineData(PackageConst.AIP_TAILIEU)]
        public void AipTextSchemaHasTwentyOneElements(int packageType)
        {
            Assert.Equal(AipTextElements, ElementNames(packageType, PackageSchemaConst.METADATA_TEXT));
        }

        [Theory]
        [InlineData(PackageConst.AIP_HOSO, "http://www.ra.ee/METS/v01/IP.xml")]
        [InlineData(PackageConst.AIP_TAILIEU, "http://www.ra.ee/METS/v01/IP.xml")]
        public async Task AipRepresentationHasOwnUuidFolder(int packageType, string profile)
        {
            var entries = await BuildAsync(CreatePackage(packageType));

            var metsPath = Assert.Single(entries.Keys, k => k.StartsWith("representations/uuid-") && k.EndsWith("/METS.xml"));
            var folder = metsPath.Split('/')[1];
            Assert.Contains($"representations/{folder}/metadata/preservation/PREMIS_{folder}.xml", entries.Keys);
            Assert.Contains("schemas/METS.xsd", entries.Keys);
            Assert.Contains("schemas/premis.xsd", entries.Keys);
            var representation = Load(entries[metsPath]).Root!;
            Assert.Equal(folder, (string?)representation.Attribute("OBJID"));
            Assert.Equal(profile, (string?)representation.Attribute("PROFILE"));
            var root = Load(entries["METS.xml"]);
            Assert.Empty(root.Descendants(Mets + "altRecordID"));
            Assert.DoesNotContain(root.Descendants(Mets + "note"), n => n.Attributes().Any(a => a.Value == "IDENTIFICATIONCODE"));
            Assert.Contains(root.Descendants(Mets + "fileGrp"), g => (string?)g.Attribute("USE") == $"Representations/urn:PTEST:uuid:{folder["uuid-".Length..]}");
        }

        [Theory]
        [InlineData(null, "HS1")]
        [InlineData("DK-2026-01", "DK-2026-01")]
        public async Task SipKeepsRep1AndWritesRegistrationCode(string? registrationCode, string expected)
        {
            var package = CreatePackage(PackageConst.SIP_HOSO);
            package.PackageCode = "HS1";
            package.RegistrationCode = registrationCode;

            var entries = await BuildAsync(package);

            Assert.Contains("representations/rep1/METS.xml", entries.Keys);
            Assert.DoesNotContain("schemas/METS.xsd", entries.Keys);
            Assert.Equal(expected, Load(entries["METS.xml"]).Descendants(Mets + "altRecordID").Single().Value);
        }

        [Fact]
        public async Task DipHasTt05MetsSchema()
        {
            var entries = await BuildAsync(CreatePackage(PackageConst.DIP));

            Assert.Contains("schemas/METS.xsd", entries.Keys);
            Assert.DoesNotContain("schemas/premis.xsd", entries.Keys);
        }

        [Fact]
        public void AipDocumentPackageSchemaHasTotalDoc()
        {
            Assert.Equal(["arcFileCode", "title", "source", "totalDoc", "description"], ElementNames(PackageConst.AIP_TAILIEU, PackageSchemaConst.METADATA_PACKAGE));
        }

        [Theory]
        [InlineData(PackageConst.AIP_HOSO, "transfer")]
        [InlineData(PackageConst.AIP_TAILIEU, "transfer")]
        [InlineData(PackageConst.DIP, "dissemination")]
        public async Task PremisLinksPointToDeclaredObjectsAndAgents(int packageType, string eventType)
        {
            var entries = await BuildAsync(CreatePackage(packageType));

            var premis = AssertPremis(entries);
            Assert.Equal([eventType], premis.Root!.Elements(Premis + "event").Select(e => e.Element(Premis + "eventType")!.Value));
        }

        [Theory]
        [InlineData(PackageConst.AIP_HOSO)]
        [InlineData(PackageConst.SIP_HOSO)]
        [InlineData(PackageConst.DIP)]
        public async Task MetsChecksumsMatchFiles(int packageType)
        {
            var entries = await BuildAsync(CreatePackage(packageType));

            foreach (var metsPath in entries.Keys.Where(k => k.EndsWith("METS.xml", StringComparison.Ordinal)))
            {
                var folder = metsPath[..^"METS.xml".Length];
                var mets = Load(entries[metsPath]);
                var references = mets.Descendants(Mets + "mdRef").Select(m => ((string)m.Attribute(Xlink + "href")!, (string)m.Attribute("CHECKSUM")!))
                    .Concat(mets.Descendants(Mets + "file").Select(f => ((string)f.Element(Mets + "FLocat")!.Attribute(Xlink + "href")!, (string)f.Attribute("CHECKSUM")!)))
                    .ToList();
                Assert.NotEmpty(references);
                Assert.All(references, r => Assert.Equal(r.Item2, Convert.ToHexString(SHA256.HashData(entries[folder + r.Item1]))));
            }
        }

        // Hai người trùng họ tên vẫn là hai tác nhân; văn bản không còn trong gói thì sự kiện gắn vào gói
        [Fact]
        public async Task ArchivePremisKeepsHistoryAndSourcePackage()
        {
            var package = CreatePackage(PackageConst.AIP_HOSO);
            package.SipObjid = "uuid-SIP";
            package.Events =
            [
                new PackageArchiveEventDto { EventType = "accession", EventDate = new DateTime(2026, 1, 1), AgentUserId = "a", AgentName = "Nguyễn Văn A", IsSuccess = true },
                new PackageArchiveEventDto { EventType = "metadata modification", EventDate = new DateTime(2026, 1, 2), AgentUserId = "b", AgentName = "Nguyễn Văn A", IsSuccess = true, DocKey = "TEST.2026.1.2" },
                new PackageArchiveEventDto { EventType = "deletion", EventDate = new DateTime(2026, 1, 3), AgentName = "Hệ thống", IsSuccess = true, DocKey = "TEST.2026.1.9" },
                new PackageArchiveEventDto { EventType = "information package creation", EventDate = new DateTime(2026, 1, 4), AgentName = "Hệ thống", IsSuccess = true },
            ];

            var premis = AssertPremis(await BuildAsync(package));

            var representation = premis.Root!.Elements(Premis + "object").First();
            Assert.Equal("uuid-SIP", representation.Element(Premis + "originalName")!.Value);
            Assert.EndsWith(OBJID, representation.Descendants(Premis + "contentLocationValue").Single().Value);
            var events = premis.Root.Elements(Premis + "event").ToList();
            Assert.Equal(["accession", "metadata modification", "deletion", "information package creation"], events.Select(e => e.Element(Premis + "eventType")!.Value));
            Assert.Equal(3, premis.Root.Elements(Premis + "agent").Count());
            Assert.Equal(["UUID", "Doc", "UUID", "UUID"], events.Select(e => e.Element(Premis + "linkingObjectIdentifier")!.Elements().First().Value));
        }

        private static List<string> ElementNames(int packageType, int metadataType)
        {
            return PackagingSeedData.Schemas.Single(s => s.PackageType == packageType && s.MetadataType == metadataType).Fields.Select(f => f.ElementName).ToList();
        }

        // Hai tệp PREMIS cùng nội dung; mọi liên kết trong sự kiện trỏ tới đối tượng, tác nhân đang khai; mỗi tệp dữ liệu có mã băm
        private static XDocument AssertPremis(Dictionary<string, byte[]> entries)
        {
            var paths = entries.Keys.Where(k => k.Contains("/preservation/")).ToList();
            Assert.Equal(2, paths.Count);
            Assert.Equal(entries[paths[0]], entries[paths[1]]);

            var premis = Load(entries[paths[0]]);
            var objects = premis.Root!.Elements(Premis + "object").ToList();
            Assert.All(objects, o => Assert.Equal((string?)o.Attribute(Xsi + "type"), o.Element(Premis + "objectCategory")?.Value));
            Assert.Equal("representation", objects[0].Element(Premis + "objectCategory")!.Value);

            var objectIds = objects.Select(o => Identifier(o.Element(Premis + "objectIdentifier")!)).ToHashSet();
            var agentIds = premis.Root.Elements(Premis + "agent").Select(a => Identifier(a.Element(Premis + "agentIdentifier")!)).ToList();
            var eventIds = premis.Root.Elements(Premis + "event").Select(e => Identifier(e.Element(Premis + "eventIdentifier")!)).ToHashSet();
            Assert.Equal(agentIds.Count, agentIds.Distinct().Count());
            foreach (var premisEvent in premis.Root.Elements(Premis + "event"))
            {
                Assert.Contains(Identifier(premisEvent.Element(Premis + "linkingObjectIdentifier")!), objectIds);
                Assert.All(premisEvent.Elements(Premis + "linkingAgentIdentifier"), a => Assert.Contains(Identifier(a), agentIds));
            }
            Assert.All(premis.Root.Descendants(Premis + "linkingEventIdentifier"), e => Assert.Contains(Identifier(e), eventIds));

            var digests = premis.Root.Descendants(Premis + "messageDigest").Select(d => d.Value).ToHashSet();
            Assert.All(entries.Where(e => e.Key.Contains("/data/")), e => Assert.Contains(Convert.ToHexString(SHA256.HashData(e.Value)).ToLowerInvariant(), digests));
            return premis;
        }

        private static (string, string) Identifier(XElement element)
        {
            var values = element.Elements().Take(2).Select(e => e.Value).ToList();
            return (values[0], values[1]);
        }

        private static XDocument Load(byte[] content)
        {
            using var stream = new MemoryStream(content);
            return XDocument.Load(stream);
        }

        private static byte[] FileContent(string objectKey)
        {
            return System.Text.Encoding.UTF8.GetBytes($"%PDF {objectKey}");
        }

        private static PackageArchiveDto CreatePackage(int packageType)
        {
            var schemas = PackagingSeedData.Schemas.Where(s => s.PackageType == packageType).ToList();
            var packageSchema = schemas.Single(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE);
            var textSchema = schemas.Single(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT);
            return new PackageArchiveDto
            {
                PackageType = packageType,
                Objid = OBJID,
                PackageCode = "TEST.2026.1",
                FondsCode = "PTEST",
                BuiltBy = "Người đóng gói",
                ArchiveCode = "LT",
                ArchiveName = "Lưu trữ thử",
                MetadataFilePrefix = packageSchema.MetadataFilePrefix,
                Metadata = packageSchema.Fields.Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = "1" }).ToList(),
                Schemas = schemas.Select(s => new PackageArchiveSchemaDto { XsdFileName = s.XsdFileName, ElementNames = s.Fields.Select(f => f.ElementName).ToList() }).ToList(),
                Files = new[] { "TEST.2026.1.1", "TEST.2026.1.2" }.Select(docId => new PackageArchiveFileDto
                {
                    MetadataType = PackageSchemaConst.METADATA_TEXT,
                    DocKey = docId,
                    Extension = ".pdf",
                    MimeType = "application/pdf",
                    ObjectKey = docId,
                    Sha256 = Convert.ToHexString(SHA256.HashData(FileContent(docId))),
                    MetadataFilePrefix = textSchema.MetadataFilePrefix,
                    Metadata = textSchema.Fields.Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = "1" }).ToList(),
                }).ToList(),
            };
        }

        // Đường dẫn trong gói (bỏ thư mục gốc) → nội dung
        private static async Task<Dictionary<string, byte[]>> BuildAsync(PackageArchiveDto package)
        {
            var zipContent = Array.Empty<byte>();
            var storage = new Mock<IFileStorageExternal>();
            storage.Setup(s => s.DownloadToAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
                .Returns((string objectKey, Stream destination, CancellationToken token) => destination.WriteAsync(FileContent(objectKey), token).AsTask());
            storage.Setup(s => s.UploadPrivateAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(async (Stream content, string _, string _, CancellationToken token) =>
                {
                    using var copy = new MemoryStream();
                    await content.CopyToAsync(copy, token);
                    zipContent = copy.ToArray();
                });
            var external = new PackageArchiveExternal(storage.Object, Mock.Of<IPackageSealExternal>(), Options.Create(new PackagingSettings { SoftwareName = "Phần mềm thử", SoftwareVersion = "1.0.0" }),
                TimeProvider.System, NullLogger<PackageArchiveExternal>.Instance);
            await external.BuildAsync(package, "goi.zip");

            using var zip = new ZipArchive(new MemoryStream(zipContent));
            var entries = new Dictionary<string, byte[]>();
            foreach (var entry in zip.Entries.Where(e => e.Name.Length > 0))
            {
                using var stream = entry.Open();
                using var copy = new MemoryStream();
                await stream.CopyToAsync(copy);
                var path = entry.FullName.Replace('\\', '/');
                entries[path[(path.IndexOf('/') + 1)..]] = copy.ToArray();
            }
            return entries;
        }
    }
}
