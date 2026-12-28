using kho.be.applications.Module.Core.Dtos.Dashboard;
using kho.be.applications.Module.Core.Implements;
using kho.be.domain.Module.Core.Entities;
using kho.be.domain.Module.Usage.Entities;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Interfaces;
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

namespace kho.be.tests.Core
{
    public class DashboardServiceTests
    {
        private const string TYPE_GROUP = "type_name";
        private readonly KhoDbContext _context = new(new DbContextOptionsBuilder<KhoDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new HttpContextAccessor());

        [Fact]
        public void FindSummary_CountsTypesAndPublishLevelsOfActiveDossiersOnly()
        {
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 1, FileCode = "HS1", Status = ArchiveConst.STATUS_ACTIVE, PublishLevel = PublishConst.LEVEL_FULL_TEXT });
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 2, FileCode = "HS2", Status = ArchiveConst.STATUS_ACTIVE });
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 3, FileCode = "HS3", Status = ArchiveConst.STATUS_DESTROYED });
            _context.DocumentFields.Add(new DocumentField { Id = 1, Code = ArchiveConst.ELEMENT_TYPE_NAME });
            AddDocument(1, 1, "02");
            AddDocument(2, 1, "02");
            AddDocument(3, 2, "Loại lạ");
            AddDocument(4, 2, null);
            AddDocument(5, 3, "02");
            _context.SaveChanges();

            var summary = CreateService().FindSummary();

            Assert.Equal(4, summary.DocumentCount);
            Assert.Equal([("Quyết định", 2), ("Loại lạ", 1)], summary.DocumentTypes.Select(t => (t.TypeName, t.Count)));
            Assert.Equal([1, 0, 1], summary.PublishLevels.Select(l => l.Count));
        }

        [Fact]
        public void FindActivity_GroupsReceivedDossiersAndRequestsByDay()
        {
            var day = new DateTime(2026, 12, 22);
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 1, FileCode = "HS1", Status = ArchiveConst.STATUS_ACTIVE, DecidedDate = day.AddHours(8) });
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 2, FileCode = "HS2", Status = ArchiveConst.STATUS_ACTIVE, DecidedDate = day.AddHours(23) });
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 3, FileCode = "HS3", Status = ArchiveConst.STATUS_ACTIVE, DecidedDate = day.AddDays(1) });
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 4, FileCode = "HS4", Status = ArchiveConst.STATUS_ACTIVE, DecidedDate = day.AddDays(2) });
            _context.UsageRequests.Add(new UsageRequest { Id = 1, Code = "A", Kind = UsageRequestConst.KIND_READ, Status = UsageRequestConst.STATUS_DONE, ReceivedDate = day.AddHours(9) });
            _context.UsageRequests.Add(new UsageRequest { Id = 2, Code = "B", Kind = UsageRequestConst.KIND_COPY, Status = UsageRequestConst.STATUS_DONE, ReceivedDate = day.AddHours(10) });
            _context.SaveChanges();

            var activity = CreateService().FindActivity(new DashboardPeriodDto { FromDate = day, ToDate = day.AddDays(1) });

            Assert.Equal([(day, 2), (day.AddDays(1), 1)], activity.ReceivedDays.Select(d => (d.Date, d.Count)));
            Assert.Equal(3, activity.ReceivedDossierCount);
            Assert.Equal([UsageRequestConst.KIND_READ, UsageRequestConst.KIND_COPY], activity.RequestDays.Select(d => d.Kind).Order());
        }

        [Fact]
        public void FindAttention_ReportsBrokenSignaturesOfLatestCheck()
        {
            var now = new DateTime(2026, 12, 28);
            _context.BackgroundTasks.Add(new BackgroundTask { Id = 1, Kind = BackgroundTaskConst.KIND_SIGNATURE_CHECK, Status = BackgroundTaskConst.STATUS_SUCCEEDED, FinishedDate = now });
            _context.BackgroundTasks.Add(new BackgroundTask { Id = 2, Kind = BackgroundTaskConst.KIND_SIGNATURE_CHECK, Status = BackgroundTaskConst.STATUS_SUCCEEDED, FinishedDate = now });
            _context.ArchiveDossiers.Add(new ArchiveDossier { Id = 1, FileCode = "HS1", Status = ArchiveConst.STATUS_ACTIVE });
            AddDocument(1, 1, null);
            AddDocument(2, 1, null);
            _context.SignatureCheckItems.Add(new SignatureCheckItem { Id = 1, BackgroundTaskId = 1, DossierId = 1, DocumentId = 1, Status = SignatureCheckConst.STATUS_REVOKED, CheckedDate = now });
            _context.SignatureCheckItems.Add(new SignatureCheckItem { Id = 2, BackgroundTaskId = 2, DossierId = 1, DocumentId = 1, Status = SignatureCheckConst.STATUS_INVALID, CheckedDate = now });
            _context.SaveChanges();

            var attention = Assert.Single(CreateService().FindAttention());

            Assert.Equal((DashboardConst.ATTENTION_SIGNATURE_INVALID, 1, 2), (attention.Type, attention.Count, attention.RefId));
        }

        private void AddDocument(int id, int dossierId, string? type)
        {
            _context.ArchiveDocuments.Add(new ArchiveDocument { Id = id, DossierId = dossierId, DocId = $"VB{id}" });
            if (type != null)
            {
                _context.ArchiveDocumentDatas.Add(new ArchiveDocumentData { DocumentId = id, FieldId = 1, Value = type, ShortValue = type });
            }
        }

        private DashboardService CreateService()
        {
            var field = new PackageSchemaField { ElementName = ArchiveConst.ELEMENT_TYPE_NAME, CodeGroup = TYPE_GROUP };
            var packageConfig = new Mock<IPackageConfigService>();
            packageConfig.Setup(p => p.GetVerifyConfig(It.IsAny<int>(), It.IsAny<List<int>>())).Returns(new PackageVerifyConfig([new PackageVerifySchema(PackageSchemaConst.METADATA_TEXT, String.Empty, String.Empty, String.Empty, [field])], []));
            packageConfig.Setup(p => p.FindCodeName(It.IsAny<Dictionary<(string, string), string>>(), TYPE_GROUP, "02")).Returns("Quyết định");
            var permission = new Mock<IPermissionService>();
            permission.Setup(p => p.HasAnyPermission(It.IsAny<string>(), It.IsAny<string[]>())).Returns(true);
            return new DashboardService(_context, null!, NullLogger<DashboardService>.Instance, Mock.Of<IRequestContext>(), TimeProvider.System, permission.Object, null!, packageConfig.Object);
        }
    }
}
