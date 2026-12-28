using kho.be.infrastructure.external.Search.Implements;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;

namespace kho.be.tests.Search
{
    // Máy chủ giả ghi lại yêu cầu, không cần OpenSearch thật
    public static class FakeOpenSearchServer
    {
        // respond nhận phương thức HTTP và trả thân JSON, null là 404
        public static List<(string Method, string Path, string Body)> Run(int requestCount, Func<string, string?> respond, Action<OpenSearchExternal> act)
        {
            var port = Random.Shared.Next(20000, 40000);
            var requests = new List<(string, string, string)>();
            using var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            listener.Start();
            // Nhận đủ là tự kết thúc: đóng HttpListener khi đang chờ yêu cầu làm sập tiến trình test
            var server = Task.Run(() =>
            {
                for (var i = 0; i < requestCount; i++)
                {
                    var context = listener.GetContext();
                    using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    requests.Add((context.Request.HttpMethod, context.Request.Url!.AbsolutePath, reader.ReadToEnd()));
                    var body = respond(context.Request.HttpMethod);
                    context.Response.ContentType = "application/json";
                    context.Response.StatusCode = body == null ? 404 : 200;
                    if (!String.IsNullOrEmpty(body))
                    {
                        context.Response.OutputStream.Write(Encoding.UTF8.GetBytes(body));
                    }
                    context.Response.Close();
                }
            });
            act(new OpenSearchExternal(Options.Create(new OpenSearchSettings { Url = $"http://127.0.0.1:{port}", IndexPrefix = "kho" })));
            Assert.True(server.Wait(TimeSpan.FromSeconds(10)));
            return requests;
        }
    }
}
