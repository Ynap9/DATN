using System.Net;
using System.Text;
using System.Text.Json;
using kho.be.applications.Base.Dtos.Search;
using kho.be.infrastructure.external.Search.Implements;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;

namespace kho.be.tests.Search
{
    public class OpenSearchPageIndexTests
    {
        [Fact]
        public void CreatePageIndex_WhenMissing_MapsEveryFieldOfPage()
        {
            var requests = CreatePageIndex(aliasExists: false);

            var create = Assert.Single(requests, r => r.Method == "PUT");
            Assert.Equal("/kho-pages-v1", create.Path);
            var body = JsonDocument.Parse(create.Body).RootElement;
            Assert.True(body.GetProperty("aliases").TryGetProperty("kho-pages", out _));
            var mapped = body.GetProperty("mappings").GetProperty("properties").EnumerateObject().Select(p => p.Name).Order();
            var expected = typeof(SearchPageDto).GetProperties().Select(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name)).Order();
            Assert.Equal(expected, mapped);
        }

        [Fact]
        public void CreatePageIndex_AppliesAbbreviationOnlyWhenSearching()
        {
            var create = Assert.Single(CreatePageIndex(aliasExists: false), r => r.Method == "PUT");

            var analyzers = JsonDocument.Parse(create.Body).RootElement.GetProperty("settings").GetProperty("analysis").GetProperty("analyzer");
            Assert.DoesNotContain("vi_abbreviation", analyzers.GetProperty("vi_text").ToString());
            Assert.DoesNotContain("vi_abbreviation", analyzers.GetProperty("vi_fold").ToString());
            Assert.Contains("vi_abbreviation", analyzers.GetProperty("vi_text_search").ToString());
            Assert.Contains("vi_abbreviation", analyzers.GetProperty("vi_fold_search").ToString());
            // Quy tắc i / y phải áp cả lúc lưu và lúc tìm, lệch một bên là không khớp nhau
            Assert.All(analyzers.EnumerateObject(), analyzer => Assert.Contains("vi_i_y", analyzer.Value.ToString()));
        }

        [Fact]
        public void CreatePageIndex_KeepsAccentedAbbreviationOutOfFoldedText()
        {
            var create = Assert.Single(CreatePageIndex(aliasExists: false), r => r.Method == "PUT");

            var analysis = JsonDocument.Parse(create.Body).RootElement.GetProperty("settings").GetProperty("analysis");
            var synonyms = analysis.GetProperty("filter").GetProperty("vi_abbreviation").GetProperty("synonyms").EnumerateArray().Select(s => s.GetString());
            var foldSynonyms = analysis.GetProperty("filter").GetProperty("vi_abbreviation_fold").GetProperty("synonyms").EnumerateArray().Select(s => s.GetString());
            Assert.Contains("nđ, nghị định", synonyms);
            Assert.DoesNotContain("nđ, nghị định", foldSynonyms);
            Assert.Contains("vi_abbreviation_fold", analysis.GetProperty("analyzer").GetProperty("vi_fold_search").ToString());
        }

        [Fact]
        public void CreatePageIndex_WhenAliasExists_DoesNothing()
        {
            Assert.DoesNotContain(CreatePageIndex(aliasExists: true), r => r.Method == "PUT");
        }

        [Fact]
        public void CreateRebuildIndex_IsNotVisibleToSearchUntilSwitched()
        {
            var requests = FakeOpenSearchServer.Run(1, _ => "{\"acknowledged\":true,\"shards_acknowledged\":true}",
                external => Assert.Equal("kho-pages-20261227040506", external.CreateRebuildIndex(new DateTime(2026, 12, 27, 4, 5, 6))));

            var create = Assert.Single(requests);
            Assert.Equal("/kho-pages-20261227040506", create.Path);
            var body = JsonDocument.Parse(create.Body).RootElement;
            Assert.False(body.TryGetProperty("aliases", out var aliases) && aliases.EnumerateObject().Any());
            Assert.Equal("strict", body.GetProperty("mappings").GetProperty("dynamic").GetString());
        }

        [Fact]
        public void SwitchPageIndex_MovesAliasInOneRequest()
        {
            var requests = FakeOpenSearchServer.Run(2, method => method == "GET" ? TwoIndexes : "{\"acknowledged\":true}", external => external.SwitchPageIndex("kho-pages-20261227040506"));

            var switched = Assert.Single(requests, r => r.Method == "POST");
            Assert.Equal("/_aliases", switched.Path);
            var actions = JsonDocument.Parse(switched.Body).RootElement.GetProperty("actions").EnumerateArray().ToList();
            Assert.Equal("kho-pages-v1", Assert.Single(actions, a => a.TryGetProperty("remove", out _)).GetProperty("remove").GetProperty("index").GetString());
            Assert.Equal("kho-pages-20261227040506", Assert.Single(actions, a => a.TryGetProperty("add", out _)).GetProperty("add").GetProperty("index").GetString());
        }

        [Fact]
        public void DeleteUnusedPageIndexes_KeepsIndexInUse()
        {
            var requests = FakeOpenSearchServer.Run(2, method => method == "GET" ? TwoIndexes : "{\"acknowledged\":true}", external => external.DeleteUnusedPageIndexes());

            Assert.Equal("/kho-pages-*", Uri.UnescapeDataString(Assert.Single(requests, r => r.Method == "GET").Path));
            Assert.Equal("/kho-pages-20261227040506", Assert.Single(requests, r => r.Method == "DELETE").Path);
        }

        private const string TwoIndexes = "{\"kho-pages-v1\":{\"aliases\":{\"kho-pages\":{}}},\"kho-pages-20261227040506\":{\"aliases\":{}}}";

        // Đã có chỉ mục thì chỉ có lượt hỏi, chưa có thì thêm lượt tạo
        private static List<(string Method, string Path, string Body)> CreatePageIndex(bool aliasExists)
        {
            return FakeOpenSearchServer.Run(aliasExists ? 1 : 2, method => method != "HEAD" ? "{\"acknowledged\":true,\"shards_acknowledged\":true}" : aliasExists ? String.Empty : null,
                external => external.CreatePageIndex());
        }
    }
}
