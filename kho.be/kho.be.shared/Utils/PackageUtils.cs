using kho.be.shared.Constants.Packaging;

namespace kho.be.shared.Utils
{
    public static class PackageUtils
    {
        // OBJID gói: AIP "urn:<mã phông>:uuid:<UUID>", loại khác "uuid-<UUID>" (UUID chữ hoa)
        public static string BuildPackageObjid(int packageType, string fondsCode, Guid uuid)
        {
            var upperUuid = uuid.ToString().ToUpperInvariant();
            return PackageBuildConst.AIP_PACKAGE_TYPES.Contains(packageType) ? $"urn:{fondsCode}:uuid:{upperUuid}" : $"uuid-{upperUuid}";
        }

        // Tên tệp ZIP người dùng tải về
        public static string BuildPackageFileName(int packageType, string packageCode, int orderNo, string objid)
        {
            if (PackageBuildConst.AIP_FILE_NAME_FORMATS.TryGetValue(packageType, out var aipFormat))
            {
                return String.Format(aipFormat, packageCode);
            }
            return PackageBuildConst.SIP_PACKAGE_TYPES.Contains(packageType)
                ? String.Format(PackageBuildConst.SIP_FILE_NAME_FORMAT, orderNo, objid)
                : String.Format(PackageBuildConst.DIP_FILE_NAME_FORMAT, objid);
        }

        // Mã lưu trữ tài liệu trong AIP, DIP: mã hồ sơ + số thứ tự 7 ký tự
        public static string BuildArcDocCode(string fileCode, int orderNo)
        {
            return $"{fileCode}.{orderNo.ToString().PadLeft(PackageSessionConst.DOC_ORDINAL_LENGTH, '0')}";
        }
    }
}
