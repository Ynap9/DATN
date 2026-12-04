using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.DigitalSignature.Services
{
    public static class TemplateDomainService
    {
        // Mẫu chỉ dùng để ký khi người xem file thấy được khối chữ ký: không có thì chữ ký số dựng ra ô ẩn trên trang
        public static void EnsureConfigured(Template template, List<TemplatePosition> positions)
        {
            if (!positions.Any(position => IsVisibleSignature(template, position.Kind)))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotConfigured);
            }
        }

        public static void EnsureValidImage(string fileName, long length)
        {
            if (length <= 0
                || length > TemplateConst.MAX_IMAGE_BYTES
                || !TemplateConst.IMAGE_EXTENSIONS.Contains(GetExtension(fileName)))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidTemplateImage);
            }
        }

        public static string BuildObjectKey(int templateId, string imageName, string fileName)
        {
            return $"{BuildObjectKeyPrefix(templateId)}{imageName}{GetExtension(fileName)}";
        }

        public static string BuildObjectKeyPrefix(int templateId)
        {
            return $"{TemplateConst.IMAGE_OBJECT_KEY_PREFIX}/{templateId}/";
        }

        // Khối chữ ký số khi bật hiển thị; ảnh dấu / chữ ký tay chỉ là ô chữ ký khi mẫu đặt chữ ký số vào ảnh
        private static bool IsVisibleSignature(Template template, int positionKind)
        {
            return positionKind switch
            {
                TemplatePositionConst.DIGITAL_SIGNATURE => template.IsShowDigitalSignature,
                TemplatePositionConst.STAMP => template.IsDigitalSignatureInImage && !string.IsNullOrWhiteSpace(template.StampImageObjectKey),
                TemplatePositionConst.WET_SIGNATURE => template.IsDigitalSignatureInImage && !string.IsNullOrWhiteSpace(template.WetSignatureImageObjectKey),
                _ => false,
            };
        }

        private static string GetExtension(string fileName)
        {
            return Path.GetExtension(fileName).ToLowerInvariant();
        }
    }
}
