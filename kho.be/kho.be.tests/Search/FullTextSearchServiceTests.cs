using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Category.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace kho.be.tests.Search
{
    // Chỉ mục luôn trả văn bản 1 của hồ sơ 1, như lúc chưa kịp cập nhật; DB mới là nơi quyết định
    public class FullTextSearchServiceTests
    {
        private const int SubjectFieldId = 1;
        private const int ModeFieldId = 2;
        private static readonly ReaderScopeDto Reader = new(1, 2);

        [Fact]
        public void SearchDocuments_ReaderSeesSnippetOnlyWhenFullTextPublished()
        {
            Assert.Single(Assert.Single(Search(PublishConst.LEVEL_FULL_TEXT, Reader)).Pages);
            Assert.Empty(Assert.Single(Search(PublishConst.LEVEL_CATALOG, Reader)).Pages);
        }

        [Fact]
        public void SearchDocuments_ReaderDoesNotLearnContentMatchOfCatalogDossier()
        {
            Assert.Empty(Search(PublishConst.LEVEL_CATALOG, Reader, matchedMetadata: false));
            Assert.Single(Search(PublishConst.LEVEL_CATALOG, null, matchedMetadata: false));
        }

        [Fact]
        public void SearchDocuments_HidesSecretDossierAndSecretDocument()
        {
            Assert.Empty(Search(PublishConst.LEVEL_FULL_TEXT, null, dossierMode: ArchiveConst.MODE_SECRET));
            Assert.Empty(Search(PublishConst.LEVEL_FULL_TEXT, null, documentMode: ArchiveConst.MODE_SECRET));
        }

        [Fact]
        public void SearchDocuments_HidesDeletedDocument()
        {
            Assert.Empty(Search(PublishConst.LEVEL_FULL_TEXT, null, deleted: true));
        }

        [Fact]
        public void SearchDocuments_WhenServerFails_ThrowsUnavailable()
        {
            using var context = CreateContext(PublishConst.LEVEL_FULL_TEXT);
            var external = new Mock<ISearchExternal>();
            external.Setup(x => x.SearchPages(It.IsAny<SearchPageQueryDto>())).Throws(new InvalidOperationException());
            var ex = Assert.Throws<UserFriendlyException>(() => CreateService(context, external).SearchDocuments(new FindPagingFullTextDto { Keyword = "a" }, null, null, context.ArchiveDossiers));
            Assert.Equal(ErrorCodes.UsageErrorSearchUnavailable, ex.ErrorCode);
        }

        [Fact]
        public void Suggest_HidesSecretDocumentAndKeepsPopularWhenServerFails()
        {
            Assert.Equal(["từ hay tìm", "Tiêu đề hồ sơ", "Trích yếu"], Suggest());
            Assert.Equal(["từ hay tìm", "Tiêu đề hồ sơ"], Suggest(documentMode: ArchiveConst.MODE_SECRET));
            Assert.Equal(["từ hay tìm"], Suggest(serverFails: true));
        }

        [Fact]
        public void Suggest_StartsFromFirstCharacter()
        {
            Assert.Equal(["từ hay tìm", "Tiêu đề hồ sơ", "Trích yếu"], Suggest(keyword: "t"));
            Assert.Empty(Suggest(keyword: " "));
        }

        private static List<GetListFullTextDocumentDto> Search(int publishLevel, ReaderScopeDto? reader, bool matchedMetadata = true, string dossierMode = "01",
            string documentMode = "01", bool deleted = false)
        {
            using var context = CreateContext(publishLevel, dossierMode, documentMode, deleted);
            var external = new Mock<ISearchExternal>();
            external.Setup(x => x.SearchPages(It.IsAny<SearchPageQueryDto>())).Returns(new SearchPageResultDto
            {
                Total = 1,
                Documents = [new SearchDocumentHitDto { DocumentId = 1, MatchedMetadata = matchedMetadata, Pages = [new SearchPageHitDto { PageNumber = 1, Highlight = "chữ" }] }],
            });
            return CreateService(context, external).SearchDocuments(new FindPagingFullTextDto { Keyword = "a" }, null, reader, context.ArchiveDossiers).Items.ToList();
        }

        private static List<string> Suggest(string documentMode = "01", bool serverFails = false, string keyword = "tu")
        {
            using var context = CreateContext(PublishConst.LEVEL_FULL_TEXT, documentMode: documentMode);
            var external = new Mock<ISearchExternal>();
            external.Setup(x => x.SuggestDossiers(It.IsAny<string>(), null, It.IsAny<int>())).Returns([1]);
            external.Setup(x => x.SuggestDocuments(It.IsAny<string>(), null, It.IsAny<int>())).Returns([1]);
            if (serverFails)
            {
                external.Setup(x => x.SuggestDossiers(It.IsAny<string>(), null, It.IsAny<int>())).Throws(new InvalidOperationException());
            }
            return CreateService(context, external).Suggest(keyword, null, context.ArchiveDossiers);
        }

        private static FullTextSearchService CreateService(KhoDbContext context, Mock<ISearchExternal> external)
        {
            var keywordService = new Mock<ISearchKeywordService>();
            keywordService.Setup(x => x.FindPopular(It.IsAny<string>())).Returns(["từ hay tìm"]);
            return new FullTextSearchService(context, null!, NullLogger<FullTextSearchService>.Instance, Mock.Of<IRequestContext>(), TimeProvider.System, external.Object, keywordService.Object);
        }

        private static KhoDbContext CreateContext(int publishLevel, string dossierMode = "01", string documentMode = "01", bool deleted = false)
        {
            var context = new KhoDbContext(new DbContextOptionsBuilder<KhoDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new HttpContextAccessor());
            context.ArchiveDossiers.Add(new ArchiveDossier { Id = 1, Title = "Tiêu đề hồ sơ", Status = ArchiveConst.STATUS_ACTIVE, Mode = dossierMode, PublishLevel = publishLevel });
            context.ArchiveDocuments.Add(new ArchiveDocument { Id = 1, DossierId = 1, Deleted = deleted });
            context.DocumentFields.Add(new DocumentField { Id = SubjectFieldId, Code = ArchiveConst.ELEMENT_SUBJECT });
            context.DocumentFields.Add(new DocumentField { Id = ModeFieldId, Code = ArchiveConst.ELEMENT_MODE });
            context.ArchiveDocumentDatas.Add(new ArchiveDocumentData { DocumentId = 1, FieldId = SubjectFieldId, Value = "Trích yếu" });
            context.ArchiveDocumentDatas.Add(new ArchiveDocumentData { DocumentId = 1, FieldId = ModeFieldId, Value = documentMode });
            context.SaveChanges();
            return context;
        }
    }
}
