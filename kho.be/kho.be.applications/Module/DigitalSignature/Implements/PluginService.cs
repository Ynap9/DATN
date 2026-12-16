using AutoMapper;
using Microsoft.Extensions.Logging;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.DigitalSignature.Dtos.Plugin;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.DigitalSignature;

namespace kho.be.applications.Module.DigitalSignature.Implements
{
    public class PluginService : BaseService, IPluginService
    {
        private readonly IPluginSetupExternal _pluginSetupExternal;

        public PluginService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PluginService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPluginSetupExternal pluginSetupExternal
        ) : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _pluginSetupExternal = pluginSetupExternal;
        }

        // Phiên bản plugin trên máy người ký có còn được hỗ trợ không, kèm lý do khi không
        public PluginVersionDto CheckVersion(CheckPluginVersionDto dto)
        {
            _logger.LogInformation($"{nameof(CheckVersion)}, version={dto.Version}");
            var version = dto.Version?.Trim() ?? String.Empty;
            var supportedVersions = ResolveSupportedPluginVersions(_pluginSetupExternal.GetSupportedVersions());
            var reason = ResolveUnsupportedPluginReason(version, supportedVersions);

            return new PluginVersionDto
            {
                Version = version,
                IsSupported = reason == null,
                SupportedVersions = supportedVersions,
                Reason = reason,
            };
        }

        // Tên bộ cài plugin và máy chủ có sẵn bộ cài chưa
        public PluginSetupDto GetSetup()
        {
            _logger.LogInformation($"{nameof(GetSetup)}");
            return new PluginSetupDto
            {
                FileName = _pluginSetupExternal.GetSetupFileName(),
                Exists = _pluginSetupExternal.ExistsSetupFile(),
            };
        }

        // Nội dung bộ cài plugin để tải về
        public PluginSetupFileDto GetSetupContent()
        {
            _logger.LogInformation($"{nameof(GetSetupContent)}");
            return _pluginSetupExternal.OpenSetupFile();
        }

        // Cấu hình chưa khai phiên bản nào thì dùng danh sách mặc định
        public static IReadOnlyList<string> ResolveSupportedPluginVersions(IReadOnlyList<string> configuredVersions)
        {
            return configuredVersions.Count > 0 ? configuredVersions : PluginConst.DEFAULT_SUPPORTED_VERSIONS;
        }

        private static string? ResolveUnsupportedPluginReason(string version, IReadOnlyList<string> supportedVersions)
        {
            if (version.Length == 0)
            {
                return PluginConst.VERSION_MISSING_REASON;
            }
            return supportedVersions.Any(v => string.Equals(v.Trim(), version, StringComparison.OrdinalIgnoreCase))
                ? null
                : string.Format(PluginConst.VERSION_UNSUPPORTED_REASON, version);
        }
    }
}
