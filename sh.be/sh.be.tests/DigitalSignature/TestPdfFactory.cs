using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using System.Text;

namespace sh.be.tests.DigitalSignature
{
    public static class TestPdfFactory
    {
        public static byte[] CreateWithXrefTable()
        {
            using var document = new PdfDocument();
            document.AddPage();
            using var stream = new MemoryStream();
            document.Save(stream, false);
            return stream.ToArray();
        }

        public static byte[] CreateWithPages(int pageCount, int rotate = 0, PdfRectangle? cropBox = null)
        {
            using var document = new PdfDocument();
            for (var i = 0; i < pageCount; i++)
            {
                var page = document.AddPage();
                page.Rotate = rotate;
                if (cropBox != null)
                {
                    page.CropBox = cropBox;
                }
            }
            using var stream = new MemoryStream();
            document.Save(stream, false);
            return stream.ToArray();
        }

        public static byte[] CreateWithCatalogEntries()
        {
            using var document = new PdfDocument();
            document.AddPage();
            document.Internals.Catalog.Elements["/OutputIntents"] = new PdfArray(document);
            document.Internals.Catalog.Elements["/Lang"] = new PdfString("vi");
            using var stream = new MemoryStream();
            document.Save(stream, false);
            return stream.ToArray();
        }

        // AcroForm, mảng /Fields và mảng /Annots đều là object riêng, kiểu một số phần mềm tạo PDF vẫn ghi
        public static byte[] CreateWithIndirectForm()
        {
            var body = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();
            foreach (var obj in new[]
            {
                "1 0 obj\n<< /Type /Catalog /Pages 2 0 R /AcroForm 4 0 R >>\nendobj\n",
                "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
                "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Annots 6 0 R >>\nendobj\n",
                "4 0 obj\n<< /Fields 5 0 R >>\nendobj\n",
                "5 0 obj\n[]\nendobj\n",
                "6 0 obj\n[ ]\nendobj\n",
            })
            {
                offsets.Add(body.Length);
                body.Append(obj);
            }

            var xrefOffset = body.Length;
            body.Append("xref\n0 7\n0000000000 65535 f\r\n");
            offsets.ForEach(offset => body.Append(offset.ToString("D10")).Append(" 00000 n\r\n"));
            body.Append($"trailer\n<< /Size 7 /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
            return Encoding.Latin1.GetBytes(body.ToString());
        }

        public static byte[] CreateWithXrefStream()
        {
            var body = new StringBuilder("%PDF-1.5\n");
            var offsets = new List<int>();
            foreach (var obj in new[]
            {
                "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
                "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
                "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>\nendobj\n",
            })
            {
                offsets.Add(body.Length);
                body.Append(obj);
            }

            var xrefOffset = body.Length;
            offsets.Add(xrefOffset);
            var entries = new List<byte> { 0, 0, 0, 0, 0, 255 };
            foreach (var offset in offsets)
            {
                entries.AddRange([1, (byte)(offset >> 24), (byte)(offset >> 16), (byte)(offset >> 8), (byte)offset, 0]);
            }

            body.Append($"4 0 obj\n<< /Type /XRef /Size 5 /W [1 4 1] /Root 1 0 R /Length {entries.Count} >>\nstream\n");
            body.Append(Encoding.Latin1.GetString(entries.ToArray()));
            body.Append($"\nendstream\nendobj\nstartxref\n{xrefOffset}\n%%EOF\n");
            return Encoding.Latin1.GetBytes(body.ToString());
        }
    }
}
