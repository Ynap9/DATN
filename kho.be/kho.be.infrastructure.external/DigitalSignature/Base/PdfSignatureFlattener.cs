using PdfSharp.Pdf;

namespace kho.be.infrastructure.external.DigitalSignature.Base
{
    public static class PdfSignatureFlattener
    {
        // Bỏ dữ liệu chữ ký của tệp sắp bị sửa nội dung, giữ hình khối chữ ký trên trang: chữ ký cũ không còn khớp byte,
        // để lại thì trình đọc PDF báo tài liệu có chữ ký không hợp lệ
        public static void Flatten(PdfDocument document)
        {
            foreach (var page in document.Pages)
            {
                var annotations = page.Elements.GetArray("/Annots");
                for (var index = (annotations?.Elements.Count ?? 0) - 1; index >= 0; index--)
                {
                    var annotation = annotations!.Elements.GetDictionary(index);
                    if (annotation == null || !IsSignatureField(annotation))
                    {
                        continue;
                    }
                    if (annotation.Elements.GetDictionary("/AP") == null)
                    {
                        annotations.Elements.RemoveAt(index);
                        continue;
                    }
                    foreach (var key in new[] { "/FT", "/V", "/T", "/TU", "/Ff", "/Parent", "/Lock", "/SV", "/MK", "/DA", "/A", "/AA" })
                    {
                        annotation.Elements.Remove(key);
                    }
                    annotation.Elements.SetName("/Subtype", "/Stamp");
                }
            }

            var catalog = document.Internals.Catalog;
            var form = catalog.Elements.GetDictionary("/AcroForm");
            var fields = form?.Elements.GetArray("/Fields");
            for (var index = (fields?.Elements.Count ?? 0) - 1; index >= 0; index--)
            {
                // Trường gộp chung với khối hiển thị đã mất /FT ở vòng trên nên nhận theo /Stamp
                var field = fields!.Elements.GetDictionary(index);
                if (field == null || IsSignatureField(field) || field.Elements.GetName("/Subtype") == "/Stamp")
                {
                    fields.Elements.RemoveAt(index);
                }
            }
            form?.Elements.Remove("/SigFlags");
            if (fields == null || fields.Elements.Count == 0)
            {
                catalog.Elements.Remove("/AcroForm");
            }
            catalog.Elements.Remove("/DSS");
            catalog.Elements.Remove("/Perms");
        }

        private static bool IsSignatureField(PdfDictionary field)
        {
            return field.Elements.GetName("/FT") == "/Sig" || field.Elements.GetDictionary("/Parent")?.Elements.GetName("/FT") == "/Sig";
        }
    }
}
