using kho.be.applications.Base.Dtos.Search;
using System.Text.Json;

namespace kho.be.tests.Search
{
    public class OpenSearchSearchPagesTests
    {
        private const string OneHit = """
            {"hits":{"total":{"value":1,"relation":"eq"},"hits":[{"_index":"kho-pages-v1","_id":"7-1","_score":1,"_source":{"documentId":7},"matched_queries":["metadata"],
            "highlight":{"subject":["<mark>nghị</mark> định"],"subject.fold":["<mark>nghị</mark>  <mark>định</mark>"]},
            "inner_hits":{"pages":{"hits":{"total":{"value":2,"relation":"eq"},"hits":[
            {"_index":"kho-pages-v1","_id":"7-2","_score":1,"_source":{"pageNumber":2},"highlight":{"content":["&lt;b&gt; <mark>nghị</mark>"]}},
            {"_index":"kho-pages-v1","_id":"7-1","_score":1,"_source":{"pageNumber":1}}]}}}}]},"aggregations":{"cardinality#documents":{"value":12345}}}
            """;

        [Fact]
        public void SearchPages_ForReader_LimitsContentToFullTextDossiers()
        {
            var query = Search(new SearchPageQueryDto { Keyword = "nghị định", Take = 20, Reader = new ReaderScopeDto(1, 2) });
            var filters = query.GetProperty("filter").ToString();
            Assert.Contains("nationalityScope", filters);
            Assert.Contains("organizationScope", filters);
            Assert.Contains("publishLevel", filters);
            Assert.Contains("publishLevel", query.GetProperty("should")[1].GetProperty("bool").GetProperty("filter").ToString());
        }

        [Fact]
        public void SearchPages_ForStaff_IgnoresPublishLevel()
        {
            var query = Search(new SearchPageQueryDto { Keyword = "nghị định", Take = 20 });
            Assert.DoesNotContain("publishLevel", query.ToString());
            Assert.Contains("status", query.GetProperty("filter").ToString());
        }

        [Theory]
        [InlineData("15/PA-STC", "15", "PA-STC")]
        [InlineData("quyết định số 15/PA-STC về giá đất", "15", "PA-STC")]
        [InlineData("325a / KH - UBND", "325a", "KH - UBND")]
        public void SearchPages_SplitsNumberAndNotation(string keyword, string number, string notation)
        {
            var metadata = Search(new SearchPageQueryDto { Keyword = keyword, Take = 20 }).GetProperty("should")[0].GetProperty("bool").GetProperty("should");
            var code = Assert.Single(metadata.EnumerateArray(), q => q.TryGetProperty("bool", out _)).GetProperty("bool").GetProperty("must");
            Assert.Equal(number, code[0].GetProperty("term").GetProperty("codeNumber").GetProperty("value").GetString());
            Assert.Equal(notation, code[1].GetProperty("term").GetProperty("codeNotation").GetProperty("value").GetString());
        }

        [Fact]
        public void SearchPages_ReadsHighlightAndCapsTotal()
        {
            SearchPageResultDto? result = null;
            FakeOpenSearchServer.Run(1, _ => OneHit, external => result = external.SearchPages(new SearchPageQueryDto { Keyword = "nghi dinh", Take = 20 }));
            Assert.Equal(10000, result!.Total);
            var document = Assert.Single(result.Documents);
            Assert.True(document.MatchedMetadata);
            Assert.Equal("<mark>nghị định</mark>", document.SubjectHighlight);
            var page = Assert.Single(document.Pages);
            Assert.Equal(2, page.PageNumber);
            Assert.Equal("&lt;b&gt; <mark>nghị</mark>", page.Highlight);
        }

        [Fact]
        public void SearchPages_BeyondWindow_DoesNotCallServer()
        {
            FakeOpenSearchServer.Run(0, _ => null, external => Assert.Empty(external.SearchPages(new SearchPageQueryDto { Keyword = "a", Skip = 9990, Take = 20 }).Documents));
        }

        private static JsonElement Search(SearchPageQueryDto query)
        {
            var request = Assert.Single(FakeOpenSearchServer.Run(1, _ => OneHit, external => external.SearchPages(query)));
            Assert.Equal("/kho-pages/_search", request.Path);
            return JsonDocument.Parse(request.Body).RootElement.GetProperty("query").GetProperty("bool");
        }
    }
}
