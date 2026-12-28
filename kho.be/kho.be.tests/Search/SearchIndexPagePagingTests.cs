using kho.be.applications.Module.Archive.Dtos.SearchIndex;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Category.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Search;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace kho.be.tests.Search
{
    public class SearchIndexPagePagingTests
    {
        [Fact]
        public void FindPagePaging_HidesSecretDossierAndSecretDocument()
        {
            Assert.Equal(["VB1", "VB1"], Find(new FindPagingSearchIndexPageDto()));
        }

        [Fact]
        public void FindPagePaging_FiltersByCodeAndSource()
        {
            Assert.Equal(["VB1"], Find(new FindPagingSearchIndexPageDto { Source = SearchIndexConst.TEXT_SOURCE_NONE }));
            Assert.Equal(2, Find(new FindPagingSearchIndexPageDto { Keyword = "HS1" }).Count);
            Assert.Empty(Find(new FindPagingSearchIndexPageDto { Keyword = "HS2" }));
        }

        private static List<string> Find(FindPagingSearchIndexPageDto dto)
        {
            using var context = new KhoDbContext(new DbContextOptionsBuilder<KhoDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new HttpContextAccessor());
            context.ArchiveDossiers.Add(new ArchiveDossier { Id = 1, FileCode = "HS1", Status = ArchiveConst.STATUS_ACTIVE, Mode = "01" });
            context.ArchiveDossiers.Add(new ArchiveDossier { Id = 2, FileCode = "HS2", Status = ArchiveConst.STATUS_ACTIVE, Mode = ArchiveConst.MODE_SECRET });
            context.ArchiveDocuments.Add(new ArchiveDocument { Id = 1, DossierId = 1, DocId = "VB1" });
            context.ArchiveDocuments.Add(new ArchiveDocument { Id = 2, DossierId = 1, DocId = "VB2" });
            context.ArchiveDocuments.Add(new ArchiveDocument { Id = 3, DossierId = 2, DocId = "VB3" });
            context.DocumentFields.Add(new DocumentField { Id = 1, Code = ArchiveConst.ELEMENT_MODE });
            context.ArchiveDocumentDatas.Add(new ArchiveDocumentData { DocumentId = 2, FieldId = 1, Value = ArchiveConst.MODE_SECRET });
            context.DocumentPageTexts.Add(new DocumentPageText { DocumentId = 1, PageNumber = 1, Text = "chữ", Source = SearchIndexConst.TEXT_SOURCE_PDF });
            context.DocumentPageTexts.Add(new DocumentPageText { DocumentId = 1, PageNumber = 2, Source = SearchIndexConst.TEXT_SOURCE_NONE });
            context.DocumentPageTexts.Add(new DocumentPageText { DocumentId = 2, PageNumber = 1, Text = "mật" });
            context.DocumentPageTexts.Add(new DocumentPageText { DocumentId = 3, PageNumber = 1, Text = "mật" });
            context.SaveChanges();
            dto.PageNumber = 1;
            dto.PageSize = 20;
            var service = new SearchIndexService(context, null!, NullLogger<SearchIndexService>.Instance, Mock.Of<IRequestContext>(), TimeProvider.System, null!, null!, null!, null!, null!, null!);
            return service.FindPagePaging(dto).Items.Select(x => x.DocId).ToList();
        }
    }
}
