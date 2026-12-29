using kho.be.applications.Module.Disposal.Implements;
using kho.be.domain.Module.Disposal.Entities;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Disposal;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace kho.be.tests.Disposal
{
    public class DisposalExtendFormTests
    {
        [Fact]
        public void FindExtendForm_ListsMissingRequiredFieldsOfDocument()
        {
            using var context = new KhoDbContext(new DbContextOptionsBuilder<KhoDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new HttpContextAccessor());
            context.ArchiveDossiers.Add(new ArchiveDossier { Id = 1, FileCode = "HS1", Status = ArchiveConst.STATUS_ACTIVE, Kind = ArchiveConst.KIND_DOSSIER });
            context.ArchiveDocuments.Add(new ArchiveDocument { Id = 1, DossierId = 1, DocId = "VB1", DocumentTypeId = 1 });
            context.DisposalListItems.Add(new DisposalListItem { Id = 1, DossierId = 1, DocumentId = 1, Status = DisposalConst.STATUS_REVIEW, Reason = DisposalConst.REASON_EXPIRED });
            context.DocumentFields.Add(new DocumentField { Id = 1, DocumentTypeId = 1, Code = "subject", Source = DocumentTypeConst.SOURCE_TT05 });
            context.DocumentFields.Add(new DocumentField { Id = 2, DocumentTypeId = 1, Code = "language", Source = DocumentTypeConst.SOURCE_TT05 });
            context.DocumentFields.Add(new DocumentField { Id = 3, DocumentTypeId = 1, Code = "note", Source = DocumentTypeConst.SOURCE_TT05 });
            context.ArchiveDocumentDatas.Add(new ArchiveDocumentData { DocumentId = 1, FieldId = 1, Value = "Trích yếu" });
            context.SaveChanges();
            List<PackageSchemaField> fields =
            [
                new() { ElementName = "subject", DisplayName = "Trích yếu", Requirement = PackageSchemaFieldConst.REQUIRED },
                new() { ElementName = "language", DisplayName = "Ngôn ngữ", Requirement = PackageSchemaFieldConst.REQUIRED },
                new() { ElementName = "note", DisplayName = "Ghi chú", Requirement = PackageSchemaFieldConst.OPTIONAL },
            ];
            var packageConfig = new Mock<IPackageConfigService>();
            packageConfig.Setup(p => p.GetVerifyConfig(It.IsAny<int>(), It.IsAny<List<int>>())).Returns(new PackageVerifyConfig([new PackageVerifySchema(PackageSchemaConst.METADATA_TEXT, String.Empty, String.Empty, String.Empty, fields)], []));
            var service = new DisposalListService(context, null!, NullLogger<DisposalListService>.Instance, Mock.Of<IRequestContext>(), TimeProvider.System,
                null!, null!, null!, packageConfig.Object, null!, null!, null!);

            Assert.Equal("Ngôn ngữ", Assert.Single(service.FindExtendForm(1).MissingFields).Label);
        }
    }
}
