using System.Net;
using System.Text;
using System.Text.Json;
using kho.be.applications.Base.Dtos.Search;
using kho.be.infrastructure.external.Search.Implements;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;

namespace kho.be.tests.Search
{
    // Máy chủ giả ghi lại yêu cầu tạo chỉ mục, không cần OpenSearch thật
    public class OpenSearchPageIndexTests
    {
        [Fact]
        public void CreatePageIndex_WhenMissing_MapsEveryFieldOfPage()
        {
            var requests = Run(aliasExists: false);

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
            var create = Assert.Single(Run(aliasExists: false), r => r.Method == "PUT");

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
            var create = Assert.Single(Run(aliasExists: false), r => r.Method == "PUT");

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
            Assert.DoesNotContain(Run(aliasExists: true), r => r.Method == "PUT");
        }

        private static List<(string Method, string Path, string Body)> Run(bool aliasExists)
        {
            var port = Random.Shared.Next(20000, 40000);
            var requests = new List<(string, string, string)>();
            using var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            listener.Start();
            var server = Task.Run(() =>
            {
                while (listener.IsListening)
                {
                    try
                    {
                        var context = listener.GetContext();
                        using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                        requests.Add((context.Request.HttpMethod, context.Request.Url!.AbsolutePath, reader.ReadToEnd()));
                        context.Response.ContentType = "application/json";
                        context.Response.StatusCode = context.Request.HttpMethod == "HEAD" && !aliasExists ? 404 : 200;
                        if (context.Request.HttpMethod != "HEAD")
                        {
                            context.Response.OutputStream.Write(Encoding.UTF8.GetBytes("{\"acknowledged\":true,\"shards_acknowledged\":true,\"index\":\"kho-pages-v1\"}"));
                        }
                        context.Response.Close();
                    }
                    catch (HttpListenerException) { }
                    // Máy chủ giả đã dừng trước khi kịp chờ yêu cầu tiếp theo
                    catch (InvalidOperationException) { }
                }
            });
            new OpenSearchExternal(Options.Create(new OpenSearchSettings { Url = $"http://127.0.0.1:{port}", IndexPrefix = "kho" })).CreatePageIndex();
            listener.Stop();
            server.Wait();
            return requests;
        }
    }
}
