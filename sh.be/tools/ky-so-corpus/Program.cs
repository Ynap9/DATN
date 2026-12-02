using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

const int KeepMaxMegabytes = 10;
const int SamplingMilliseconds = 20;

if (args.Length < 2)
{
    Console.Error.WriteLine("Dùng: ky-so-corpus <thư mục PDF> <thư mục kết quả> [--synthetic 10,50,100,200]");
    return 1;
}

var inputDirectory = args[0];
var outputDirectory = Directory.CreateDirectory(args[1]).FullName;
var syntheticSizes = args.SkipWhile(a => a != "--synthetic").Skip(1).FirstOrDefault()?.Split(',').Select(int.Parse).ToArray() ?? [];

var files = Directory.Exists(inputDirectory) ? Directory.EnumerateFiles(inputDirectory, "*.pdf", SearchOption.AllDirectories).ToList() : [];
if (syntheticSizes.Length > 0)
{
    var syntheticDirectory = Directory.CreateDirectory(Path.Combine(outputDirectory, "synthetic")).FullName;
    foreach (var megabytes in syntheticSizes)
    {
        var path = Path.Combine(syntheticDirectory, $"synthetic-{megabytes}mb.pdf");
        File.WriteAllBytes(path, CreateSyntheticPdf(megabytes));
        files.Add(path);
    }
}

var services = new ServiceCollection();
services.AddHttpClient(TimestampConst.HTTP_CLIENT_NAME, client => client.Timeout = TimeSpan.FromSeconds(TimestampConst.TIMEOUT_SECONDS));
var httpClientFactory = services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>();
var timestampExternal = new TimestampExternal(httpClientFactory, Options.Create(new DigitalSignatureSettings()), NullLogger<TimestampExternal>.Instance);
var pdfSigner = new PdfSignerExternal(NullLogger<PdfSignerExternal>.Instance);

using var rsa = RSA.Create(3072);
var request = new CertificateRequest("CN=Corpus Signer, O=Corpus", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
File.WriteAllBytes(Path.Combine(outputDirectory, "signer.cer"), certificate.RawData);

var options = new PdfSigningOptionsDto
{
    IsShowDigitalSignature = true,
    DigitalSignatureColor = "#000000",
    DigitalSignatureFont = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT,
    DigitalSignatureFontSize = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE,
    Positions = [new PdfSigningPositionDto { Kind = TemplatePositionConst.DIGITAL_SIGNATURE, PageNumber = 1, XRatio = 0.6, YRatio = 0.02, WidthRatio = 0.35, HeightRatio = 0.05 }],
};

var report = new StringBuilder("file;size_mb;ok;error;total_ms;peak_delta_mb;peak_ratio;alloc_ratio\n");
var failures = 0;
foreach (var path in files.OrderBy(f => new FileInfo(f).Length))
{
    var pdf = File.ReadAllBytes(path);
    GC.Collect(2, GCCollectionMode.Forced, true, true);
    GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
    using var process = Process.GetCurrentProcess();
    process.Refresh();
    var baseline = process.WorkingSet64;
    var peak = baseline;
    using var sampling = new CancellationTokenSource();
    var sampler = Task.Run(async () =>
    {
        while (!sampling.IsCancellationRequested)
        {
            process.Refresh();
            peak = Math.Max(peak, process.WorkingSet64);
            await Task.Delay(SamplingMilliseconds);
        }
    });

    var allocatedBefore = GC.GetTotalAllocatedBytes(true);
    var stopwatch = Stopwatch.StartNew();
    string error = string.Empty;
    try
    {
        var context = pdfSigner.CreateContext(certificate, options);
        var prepared = pdfSigner.Prepare(pdf, context, DateTime.Now, DateTime.UtcNow);
        var signature = rsa.SignData(prepared.SignedAttributes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var token = await timestampExternal.RequestTokenAsync(signature, CancellationToken.None);
        var signedPdf = pdfSigner.Complete(prepared, signature, token, context);
        if (signedPdf.Length <= KeepMaxMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE)
        {
            File.WriteAllBytes(Path.Combine(outputDirectory, Path.GetFileName(path)), signedPdf);
        }
    }
    catch (Exception ex)
    {
        error = (ex is UserFriendlyException friendly ? $"{friendly.ErrorCode} " : $"{ex.GetType().Name} ") + ex.Message;
        failures++;
    }
    stopwatch.Stop();
    var allocatedMegabytes = (double)(GC.GetTotalAllocatedBytes(true) - allocatedBefore) / SigningBatchConst.BYTES_PER_MEGABYTE;
    sampling.Cancel();
    await sampler;

    var sizeMegabytes = (double)pdf.Length / SigningBatchConst.BYTES_PER_MEGABYTE;
    var peakDeltaMegabytes = (double)(peak - baseline) / SigningBatchConst.BYTES_PER_MEGABYTE;
    report.AppendLine(string.Join(';', Path.GetFileName(path), sizeMegabytes.ToString("0.00", CultureInfo.InvariantCulture), error.Length == 0 ? "OK" : "FAIL",
        error.Replace(';', ','), stopwatch.ElapsedMilliseconds, peakDeltaMegabytes.ToString("0.0", CultureInfo.InvariantCulture),
        (peakDeltaMegabytes / Math.Max(sizeMegabytes, 0.01)).ToString("0.0", CultureInfo.InvariantCulture),
        (allocatedMegabytes / Math.Max(sizeMegabytes, 0.01)).ToString("0.0", CultureInfo.InvariantCulture)));
    Console.WriteLine($"{(error.Length == 0 ? "OK  " : "FAIL")} {sizeMegabytes,8:0.00} MB {stopwatch.ElapsedMilliseconds,7} ms peak +{peakDeltaMegabytes,7:0.0} MB alloc x{allocatedMegabytes / Math.Max(sizeMegabytes, 0.01),5:0.0} {Path.GetFileName(path)} {error}");
}

File.WriteAllText(Path.Combine(outputDirectory, "corpus-result.csv"), report.ToString());
Console.WriteLine($"Xong: {files.Count} file, {failures} lỗi. Kết quả: {Path.Combine(outputDirectory, "corpus-result.csv")}");
return 0;

static byte[] CreateSyntheticPdf(int megabytes)
{
    var payload = new byte[(long)megabytes * SigningBatchConst.BYTES_PER_MEGABYTE];
    new Random(megabytes).NextBytes(payload);
    var output = new MemoryStream();
    var offsets = new List<long>();
    void Write(string text) => output.Write(Encoding.Latin1.GetBytes(text));

    Write("%PDF-1.4\n");
    offsets.Add(output.Position);
    Write("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
    offsets.Add(output.Position);
    Write("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
    offsets.Add(output.Position);
    Write("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R >>\nendobj\n");
    offsets.Add(output.Position);
    Write($"4 0 obj\n<< /Length {payload.Length} >>\nstream\n");
    output.Write(payload);
    Write("\nendstream\nendobj\n");
    var xrefOffset = output.Position;
    Write("xref\n0 5\n0000000000 65535 f \n");
    foreach (var offset in offsets)
    {
        Write($"{offset:D10} 00000 n \n");
    }
    Write($"trailer\n<< /Size 5 /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
    return output.ToArray();
}
