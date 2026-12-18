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
    }
}
