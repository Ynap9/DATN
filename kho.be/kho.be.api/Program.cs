using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using kho.be.api.Attributes;
using kho.be.api.Filters;
using kho.be.api.Middlewares;
using kho.be.api.Services;
using kho.be.api.Swagger;
using kho.be.api.Worker;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Health;
using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.applications.Base.Interfaces.External.Usage;
using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Base.Interfaces.External.SignalR;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Archive.Jobs;
using kho.be.applications.Module.Auth.Implements;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Implements;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Category.Jobs;
using kho.be.applications.Module.Core.Implements;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Core.Jobs;
using kho.be.applications.Module.DigitalSignature.Implements;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.applications.Module.DigitalSignature.Jobs;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Disposal.Implements;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.applications.Module.Disposal.Jobs;
using kho.be.applications.Module.Submission.Implements;
using kho.be.applications.Module.Submission.Jobs;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.applications.Module.Usage.Implements;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.applications.Module.Usage.Jobs;
using kho.be.applications.Module.Packaging.Jobs;
using kho.be.domain.Module.Auth.Entities;
using kho.be.infrastructure.data.Base;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.infrastructure.data.Persistence.Seeder;
using kho.be.infrastructure.external.BackgroundJob.Base;
using kho.be.infrastructure.external.BackgroundJob.Implements;
using kho.be.infrastructure.external.DataReader.Implements;
using kho.be.infrastructure.external.FormTemplate.Implements;
using kho.be.infrastructure.external.Usage.Implements;
using kho.be.infrastructure.external.DigitalSignature.Implements;
using kho.be.infrastructure.external.Health.Implements;
using kho.be.infrastructure.external.Mail.Implements;
using kho.be.infrastructure.external.Search.Base;
using kho.be.infrastructure.external.Search.Implements;
using kho.be.infrastructure.external.SignalR.Base;
using kho.be.infrastructure.external.SignalR.Implements;
using kho.be.infrastructure.external.Storage.Base;
using kho.be.infrastructure.external.Storage.Implements;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.SignalR;
using kho.be.shared.Constants.Swagger;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Http;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest;
using kho.be.shared.Settings;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using NLog;
using NLog.Web;
using OpenIddict.Abstractions;
using Scalar.AspNetCore;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading.RateLimiting;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
logger.Info("Starting kho.be.api...");

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Host.UseNLog();

#region db
const string connectionStringName = "KHO_DB";
string connectionString = builder.Configuration.GetConnectionString(connectionStringName) is { Length: > 0 } configuredConnectionString
    ? configuredConnectionString
    : throw new InvalidOperationException($"Thiếu ConnectionStrings:{connectionStringName} (đặt trong user-secrets của kho.be.api)");
builder.Services.AddDbContext<KhoDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions => sqlOptions.CommandTimeout(600));
});
#endregion

#region hangfire
var backgroundJobSettings = builder.Configuration.GetSection(BackgroundJobConst.CONFIG_SECTION).Get<BackgroundJobSettings>() ?? new();
builder.Services.Configure<BackgroundJobSettings>(builder.Configuration.GetSection(BackgroundJobConst.CONFIG_SECTION));
builder.Services.AddHangfireBackgroundJob(connectionString, backgroundJobSettings);
#endregion

#region signalr
builder.Services.AddSignalRNotification();
#endregion

#region cors
// Nguồn được gọi API đọc từ AllowedOrigins (tách bằng ';'), không dùng AllowedHosts vì khoá đó còn là bộ lọc Host của ASP.NET Core
var origins = (builder.Configuration["AllowedOrigins"] ?? String.Empty)
    .Split(';')
    .Where(s => !string.IsNullOrWhiteSpace(s))
    .ToArray();
bool isAllowedOrigin(string origin) => origins.Contains(CorsConstants.AnyOrigin) || origins.Contains(origin, StringComparer.OrdinalIgnoreCase);
builder.Services.AddCors(options =>
{
    options.AddPolicy(ProgramExtensions.CorsPolicy, policy => policy
        .SetIsOriginAllowed(isAllowedOrigin)
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials()
        .WithExposedHeaders("Content-Disposition"));
    options.AddPolicy(SignalRConst.CORS_POLICY, policy => policy
        .SetIsOriginAllowed(isAllowedOrigin)
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials());
});
#endregion

#region forwarded headers
// Nhật ký truy cập ghi IP gốc: sau proxy tin cậy thì RemoteIpAddress lấy từ X-Forwarded-For, request đi thẳng thì giữ nguyên
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var proxy in (builder.Configuration[ForwardedHeadersConst.KNOWN_PROXIES_KEY] ?? String.Empty)
        .Split(ForwardedHeadersConst.LIST_SEPARATOR, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        options.KnownProxies.Add(IPAddress.Parse(proxy));
    }
    foreach (var network in (builder.Configuration[ForwardedHeadersConst.KNOWN_NETWORKS_KEY] ?? String.Empty)
        .Split(ForwardedHeadersConst.LIST_SEPARATOR, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        options.KnownNetworks.Add(Microsoft.AspNetCore.HttpOverrides.IPNetwork.Parse(network));
    }
});
#endregion

#region rate limit
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(ReaderConst.REGISTER_RATE_LIMIT_POLICY, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? String.Empty,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = ReaderConst.REGISTER_LIMIT_PER_WINDOW,
            Window = TimeSpan.FromMinutes(ReaderConst.REGISTER_LIMIT_WINDOW_MINUTES),
        }));
    options.AddPolicy(SearchKeywordConst.SEARCH_RATE_LIMIT_POLICY, context => RateLimitPartition.GetFixedWindowLimiter(
        context.RequestServices.GetRequiredService<IRequestContext>().UserId ?? String.Empty,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = SearchKeywordConst.SEARCH_LIMIT_PER_MINUTE,
            Window = TimeSpan.FromMinutes(1),
        }));
    options.AddPolicy(SearchKeywordConst.SUGGEST_RATE_LIMIT_POLICY, context => RateLimitPartition.GetFixedWindowLimiter(
        context.RequestServices.GetRequiredService<IRequestContext>().UserId ?? String.Empty,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = SearchKeywordConst.SUGGEST_LIMIT_PER_MINUTE,
            Window = TimeSpan.FromMinutes(1),
        }));
    // Trả envelope như lỗi nghiệp vụ để FE hiện đúng câu báo
    options.OnRejected = async (context, cancellationToken) =>
    {
        var policyName = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
        var errorCode = policyName == ReaderConst.REGISTER_RATE_LIMIT_POLICY ? ErrorCodes.UsageErrorReaderRegisterTooMany : ErrorCodes.UsageErrorSearchTooMany;
        context.HttpContext.Response.StatusCode = StatusCodes.Status200OK;
        await context.HttpContext.Response.WriteAsJsonAsync(new ApiResponse(StatusCodeE.Error, null, errorCode, ErrorMessages.GetMessage(errorCode)), cancellationToken);
    };
});
#endregion

#region identity
var dataProtectionBuilder = builder.Services.AddDataProtection().SetApplicationName("kho.be");
string? dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (!String.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}
builder.Services.AddIdentityCore<AppUser>()
    .AddEntityFrameworkStores<KhoDbContext>()
    .AddDefaultTokenProviders();
#endregion

#region mapper
builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
#endregion

#region auth
var authServerSettings = builder.Configuration.GetSection(AuthServerConstants.CONFIG_SECTION).Get<AuthServerSettings>() ?? new();
if (Encoding.UTF8.GetByteCount(authServerSettings.SecretKey) != AuthServerConstants.SECRET_KEY_BYTES)
{
    throw new InvalidOperationException(AuthServerConstants.SECRET_KEY_MISSING_MESSAGE);
}
if (String.IsNullOrWhiteSpace(authServerSettings.ClientSecret))
{
    throw new InvalidOperationException(AuthServerConstants.CLIENT_SECRET_MISSING_MESSAGE);
}
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authServerSettings.SecretKey));
var issuer = new Uri(authServerSettings.Authority);
builder.Services.Configure<AuthServerSettings>(builder.Configuration.GetSection(AuthServerConstants.CONFIG_SECTION));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<S3Settings>(builder.Configuration.GetSection("S3"));
builder.Services.Configure<OpenSearchSettings>(builder.Configuration.GetSection(OpenSearchConst.CONFIG_SECTION));
builder.Services.Configure<BackupSettings>(builder.Configuration.GetSection("Backup"));
builder.Services.Configure<SeedAdminSettings>(builder.Configuration.GetSection(SeedConst.ADMIN_CONFIG_SECTION));
builder.Services.Configure<PluginSettings>(builder.Configuration.GetSection(PluginConst.CONFIG_SECTION));
builder.Services.Configure<DigitalSignatureSettings>(builder.Configuration.GetSection(DigitalSignatureConst.CONFIG_SECTION));
builder.Services.Configure<PackagingSettings>(builder.Configuration.GetSection(PackageBuildConst.CONFIG_SECTION));
builder.Services.Configure<ArchiveSettings>(builder.Configuration.GetSection(ArchiveConst.CONFIG_SECTION));

builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore().UseDbContext<KhoDbContext>();
    })
    .AddServer(options =>
    {
        options.SetIssuer(issuer);
        options.SetTokenEndpointUris(AuthServerConstants.TOKEN_ENDPOINT)
            .SetAuthorizationEndpointUris(AuthServerConstants.AUTHORIZATION_ENDPOINT);
        options//.AllowClientCredentialsFlow()
            .AllowPasswordFlow()
            .AllowRefreshTokenFlow()
            .AllowAuthorizationCodeFlow()
            .RequireProofKeyForCodeExchange();
        options.SetAccessTokenLifetime(TimeSpan.FromMinutes(WebSessionConstants.ACCESS_TOKEN_MINUTES))
            .SetRefreshTokenLifetime(TimeSpan.FromDays(WebSessionConstants.REFRESH_TOKEN_COOKIE_DAYS));
        //options.AcceptAnonymousClients();
        // JwtBearer đọc thẳng access token nên không mã hoá access token
        options.DisableAccessTokenEncryption();
        options.RegisterScopes(OpenIddictConstants.Scopes.OpenId, OpenIddictConstants.Scopes.OfflineAccess, OpenIddictConstants.Scopes.Profile);
        options.AddEphemeralEncryptionKey()
            .AddEphemeralSigningKey();
        // Khoá đối xứng riêng của kho: token của web thi công không dùng được ở đây
        options.AddEncryptionKey(signingKey);
        options.AddSigningKey(signingKey);
        var aspNetCoreBuilder = options.UseAspNetCore()
            .EnableAuthorizationEndpointPassthrough()
            .EnableTokenEndpointPassthrough();
        if (builder.Environment.IsDevelopment())
        {
            aspNetCoreBuilder.DisableTransportSecurityRequirement();
        }
        options.AddWebSessionCookies();
    });

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuer = true,
            ValidIssuer = issuer.AbsoluteUri,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidTypes = ["JWT", "at+jwt"],
        };
        options.RequireHttpsMetadata = false;
        options.Events = new JwtBearerEvents
        {
            // Hub SignalR nhận token qua query; web kho-web gửi token qua cookie HttpOnly khi không có header Authorization
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query[SignalRConst.ACCESS_TOKEN_QUERY];
                if (!string.IsNullOrEmpty(accessToken) && context.Request.Path.StartsWithSegments(SignalRConst.HUB_PATH))
                {
                    context.Token = accessToken;
                }
                else if (!context.Request.Headers.ContainsKey("Authorization"))
                {
                    context.Token = context.Request.Cookies[WebSessionConstants.ACCESS_TOKEN_COOKIE];
                }
                return Task.CompletedTask;
            },
        };
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme);
builder.Services.AddAuthorization();
builder.Services.AddHostedService<AuthWorker>();
builder.Services.AddHostedService<RecurringJobRegistrar>();
#endregion

#region services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IRequestContext, HttpRequestContext>();

// application services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<ITokenRevocationService, TokenRevocationService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IBackgroundJobService, BackgroundJobService>();
builder.Services.AddScoped<IBackgroundTaskService, BackgroundTaskService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISignalRService, SignalRService>();
builder.Services.AddScoped<ISystemHealthService, SystemHealthService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ITemplateService, TemplateService>();
builder.Services.AddScoped<ISigningBatchService, SigningBatchService>();
builder.Services.AddScoped<ISystemSigningService, SystemSigningService>();
builder.Services.AddKeyedScoped<ISystemSigningTargetService, ArchiveDocumentSigningService>(SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT);
builder.Services.AddKeyedScoped<ISystemSigningTargetService, SubmissionMinutesSigningService>(SystemSigningConst.REF_TYPE_SUBMISSION_MINUTES);
builder.Services.AddKeyedScoped<ISystemSigningTargetService, UsageCopySigningService>(SystemSigningConst.REF_TYPE_USAGE_COPY);
builder.Services.AddKeyedScoped<ISystemSigningTargetService, UsageInfoSigningService>(SystemSigningConst.REF_TYPE_USAGE_INFO_RESULT);
builder.Services.AddScoped<IPluginService, PluginService>();
builder.Services.AddScoped<ISignatureToolService, SignatureToolService>();
// Runner giữ lô đang ký trong RAM nên phải một bản cho cả tiến trình
builder.Services.AddSingleton<ISigningRunService, SigningRunService>();
builder.Services.AddScoped<IPackageConfigService, PackageConfigService>();
builder.Services.AddScoped<IPackageSessionService, PackageSessionService>();
builder.Services.AddScoped<IPackageBuildService, PackageBuildService>();
builder.Services.AddScoped<IAgencyService, AgencyService>();
builder.Services.AddScoped<IPreservationEventService, PreservationEventService>();
builder.Services.AddScoped<ISearchIndexService, SearchIndexService>();
builder.Services.AddScoped<IFullTextSearchService, FullTextSearchService>();
builder.Services.AddScoped<IArchiveAipService, ArchiveAipService>();
builder.Services.AddScoped<IArchiveDossierService, ArchiveDossierService>();
builder.Services.AddScoped<IArchiveDocumentService, ArchiveDocumentService>();
builder.Services.AddScoped<IArchiveImportService, ArchiveImportService>();
builder.Services.AddScoped<IArchiveEditService, ArchiveEditService>();
builder.Services.AddScoped<IDocumentTypeService, DocumentTypeService>();
builder.Services.AddScoped<IBusinessRuleService, BusinessRuleService>();
builder.Services.AddScoped<IHolidayService, HolidayService>();
builder.Services.AddScoped<IFormTemplateService, FormTemplateService>();
builder.Services.AddScoped<IWorkingDayService, WorkingDayService>();
builder.Services.AddScoped<IFondsService, FondsService>();
builder.Services.AddScoped<ITopicService, TopicService>();
builder.Services.AddScoped<IStorageMediumService, StorageMediumService>();
builder.Services.AddScoped<IIntegrityCheckService, IntegrityCheckService>();
builder.Services.AddScoped<IPublishRequestService, PublishRequestService>();
builder.Services.AddScoped<IReaderService, ReaderService>();
builder.Services.AddScoped<IUsageRequestService, UsageRequestService>();
builder.Services.AddScoped<IUsageCopyService, UsageCopyService>();
builder.Services.AddScoped<IUsageInfoService, UsageInfoService>();
builder.Services.AddScoped<IUsageDipService, UsageDipService>();
builder.Services.AddScoped<UsageCopyPurgeJob>();
builder.Services.AddScoped<SearchKeywordPurgeJob>();
builder.Services.AddScoped<ITrackingService, TrackingService>();
builder.Services.AddScoped<ILedgerService, LedgerService>();
builder.Services.AddScoped<TrackingRemindJob>();
builder.Services.AddScoped<IAccessLogService, AccessLogService>();
builder.Services.AddScoped<ISearchKeywordService, SearchKeywordService>();
builder.Services.AddScoped<IArchiveSearchService, ArchiveSearchService>();
builder.Services.AddScoped<ISubmissionRegistrationService, SubmissionRegistrationService>();
builder.Services.AddScoped<ISubmissionPackageService, SubmissionPackageService>();
builder.Services.AddScoped<ISubmissionReceiveService, SubmissionReceiveService>();
builder.Services.AddScoped<ISubmissionApprovalService, SubmissionApprovalService>();
builder.Services.AddScoped<ISubmissionDossierService, SubmissionDossierService>();
builder.Services.AddScoped<ISubmissionDueService, SubmissionDueService>();
builder.Services.AddScoped<IDocumentFileLinkService, DocumentFileLinkService>();
builder.Services.AddScoped<IDisposalListService, DisposalListService>();
builder.Services.AddScoped<IDisposalProposalService, DisposalProposalService>();
builder.Services.AddScoped<IDisposalExecutionService, DisposalExecutionService>();
builder.Services.AddScoped<IBackupService, BackupService>();
builder.Services.AddScoped<IBackupIncidentService, BackupIncidentService>();
builder.Services.AddScoped<IArchiveHistoryExportService, ArchiveHistoryExportService>();
builder.Services.AddScoped<ISignatureCheckService, SignatureCheckService>();

// jobs
builder.Services.AddScoped<BackgroundTaskJob>();
builder.Services.AddScoped<BackgroundTaskWatchdogJob>();
builder.Services.AddScoped<BackgroundTaskCleanupJob>();
builder.Services.AddScoped<SigningBatchCleanupJob>();
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SigningBatchZipBackgroundTaskHandler>(BackgroundTaskConst.KIND_SIGNING_BATCH_ZIP);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SystemSigningPrepareBackgroundTaskHandler>(BackgroundTaskConst.KIND_SYSTEM_SIGNING_PREPARE);
builder.Services.AddScoped<PackageSessionCleanupJob>();
builder.Services.AddScoped<HolidayGenerateJob>();
builder.Services.AddScoped<DisposalScanJob>();
builder.Services.AddScoped<SubmissionDueJob>();
builder.Services.AddScoped<BackupJob>();
builder.Services.AddScoped<SignatureCheckJob>();
builder.Services.AddScoped<SearchIndexJob>();
builder.Services.AddScoped<SearchReconcileJob>();
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, PackageVerifyBackgroundTaskHandler>(BackgroundTaskConst.KIND_PACKAGE_VERIFY);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, PackageBuildBackgroundTaskHandler>(BackgroundTaskConst.KIND_PACKAGE_BUILD);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, ArchiveImportBackgroundTaskHandler>(BackgroundTaskConst.KIND_ARCHIVE_IMPORT);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SubmissionPackageCheckHandler>(BackgroundTaskConst.KIND_SUBMISSION_PACKAGE_CHECK);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SubmissionReturnZipHandler>(BackgroundTaskConst.KIND_SUBMISSION_RETURN_ZIP);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SubmissionProcessZipHandler>(BackgroundTaskConst.KIND_SUBMISSION_PROCESS_ZIP);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, ArchiveAipBuildBackgroundTaskHandler>(BackgroundTaskConst.KIND_ARCHIVE_AIP_BUILD);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, IntegrityCheckBackgroundTaskHandler>(BackgroundTaskConst.KIND_INTEGRITY_CHECK);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, UsageCopyBackgroundTaskHandler>(BackgroundTaskConst.KIND_USAGE_COPY_ISSUE);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, UsageCopyBackgroundTaskHandler>(BackgroundTaskConst.KIND_USAGE_DIP_BUILD);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, BackupRunBackgroundTaskHandler>(BackgroundTaskConst.KIND_BACKUP_RUN);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, BackupRestoreBackgroundTaskHandler>(BackgroundTaskConst.KIND_BACKUP_RESTORE);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SignatureCheckBackgroundTaskHandler>(BackgroundTaskConst.KIND_SIGNATURE_CHECK);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, ArchiveTimestampBackgroundTaskHandler>(BackgroundTaskConst.KIND_ARCHIVE_TIMESTAMP);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, DisposalExecuteBackgroundTaskHandler>(BackgroundTaskConst.KIND_DISPOSAL_EXECUTE);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SearchRebuildBackgroundTaskHandler>(BackgroundTaskConst.KIND_SEARCH_REBUILD);
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddKeyedScoped<IBackgroundTaskHandler, DevDelayBackgroundTaskHandler>(BackgroundTaskConst.KIND_DEV_DELAY);
}

// third-party services
builder.Services.AddScoped<IMailExternal, MailExternal>();
builder.Services.AddScoped<IFileStorageExternal, S3FileStorageExternal>();
builder.Services.AddScoped<IBackupStorageExternal, S3BackupStorageExternal>();
builder.Services.AddSingleton<ISearchExternal, OpenSearchExternal>();
builder.Services.AddSingleton<IPdfTextExternal, PdfTextExternal>();
builder.Services.AddScoped<IBackgroundJobExternal, HangfireBackgroundJobExternal>();
builder.Services.AddSingleton<ISignalRExternal, SignalRExternal>();
builder.Services.AddSingleton<ISystemHealthExternal, SystemHealthExternal>();
builder.Services.AddScoped<ISampleFileExternal, SampleFileExternal>();
builder.Services.AddScoped<IPluginSetupExternal, PluginSetupExternal>();
builder.Services.AddScoped<IExcelExternal, ExcelExternal>();
builder.Services.AddSingleton<IFormTemplatePdfExternal, FormTemplatePdfExternal>();
builder.Services.AddSingleton<IReadingCopyPdfExternal, ReadingCopyPdfExternal>();
builder.Services.AddScoped<IExcelReaderExternal, ExcelReaderExternal>();
builder.Services.AddScoped<IPackageFileInspectExternal, PackageFileInspectExternal>();
builder.Services.AddScoped<IPackageArchiveExternal, PackageArchiveExternal>();
builder.Services.AddSingleton<IRevocationExternal, RevocationExternal>();
builder.Services.AddSingleton<ISignatureValidatorExternal, SignatureValidatorExternal>();
builder.Services.AddSingleton<ICertificateValidatorExternal, CertificateValidatorExternal>();
builder.Services.AddSingleton<ISigningQueueExternal, SigningQueueExternal>();
builder.Services.AddSingleton<IPdfSignerExternal, PdfSignerExternal>();
builder.Services.AddSingleton<ITimestampExternal, TimestampExternal>();
builder.Services.AddSingleton<IArchiveTimestampExternal, ArchiveTimestampExternal>();
builder.Services.AddSingleton<IPackageSealExternal, PackageSealExternal>();
builder.Services.AddSingleton<ISigningEvidenceExternal, SigningEvidenceExternal>();
builder.Services.AddHttpClient(TimestampConst.HTTP_CLIENT_NAME, client => client.Timeout = TimeSpan.FromSeconds(TimestampConst.TIMEOUT_SECONDS));
builder.Services.AddHttpClient(RevocationConst.HTTP_CLIENT_NAME, client => client.Timeout = TimeSpan.FromSeconds(RevocationConst.TIMEOUT_SECONDS));
#endregion

builder.Services.AddControllers(options =>
{
    options.Conventions.Add(new ModuleGroupConvention());
    options.Conventions.Add(new DevelopmentOnlyConvention(builder.Environment.IsDevelopment()));
    // Khoá ghi khi đang sao lưu chạy cho mọi action
    options.Filters.Add<BackupLockFilter>();
});

// DB bắt buộc nên lỗi là Unhealthy (/health trả 503); kho file, tác vụ nền và máy chủ tìm kiếm chỉ làm hỏng một phần chức năng nên Degraded
var checkTimeout = TimeSpan.FromSeconds(SystemHealthConst.CHECK_TIMEOUT_SECONDS);
builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>(SystemHealthConst.DATABASE_CHECK_NAME, HealthStatus.Unhealthy, timeout: checkTimeout)
    .AddCheck<S3HealthCheck>(SystemHealthConst.STORAGE_CHECK_NAME, HealthStatus.Degraded, timeout: checkTimeout)
    .AddCheck<HangfireHealthCheck>(SystemHealthConst.BACKGROUND_JOB_CHECK_NAME, HealthStatus.Degraded, timeout: checkTimeout)
    .AddCheck<OpenSearchHealthCheck>(SystemHealthConst.SEARCH_CHECK_NAME, HealthStatus.Degraded, timeout: checkTimeout);

builder.Services.AddEndpointsApiExplorer();

#region api version
var apiVersionSettings = builder.Configuration.GetSection(ApiVersionConstants.CONFIG_SECTION).Get<ApiVersionSettings>() ?? new();
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = ApiVersionParser.Default.Parse(ApiVersionConstants.DEFAULT_VERSION);
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
    foreach (var sunset in apiVersionSettings.Sunsets)
    {
        var sunsetPolicy = options.Policies.Sunset(ApiVersionParser.Default.Parse(sunset.Version)).Effective(sunset.Date);
        if (!string.IsNullOrWhiteSpace(sunset.Link))
        {
            sunsetPolicy.Link(sunset.Link);
        }
    }
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = ApiVersionConstants.GROUP_NAME_FORMAT;
    options.FormatGroupName = (module, apiVersionGroupName) => module;
    options.SubstituteApiVersionInUrl = true;
});
builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();
#endregion

builder.Services.AddSwaggerGen(c =>
{
    c.DocInclusionPredicate((docName, apiDesc) =>
    {
        if (apiDesc.GetApiVersion() is not ApiVersion apiVersion)
        {
            return false;
        }
        var apiVersionGroupName = SwaggerDocumentName.BuildApiVersionGroupName(apiVersion);
        return docName == SwaggerDocumentName.Build(apiVersionGroupName, SwaggerConstants.ALL)
            || docName == SwaggerDocumentName.Build(apiVersionGroupName, apiDesc.GroupName);
    });
    c.DocumentFilter<ModuleTagGroupDocumentFilter>();
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Nhập 'Bearer' [dấu cách] rồi access token.",
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer",
                },
            },
            Array.Empty<string>()
        },
    });
});

var app = builder.Build();

#region migrate + seed
// Migration chạy trước seeder; không dùng EnsureCreated vì trộn hai cách thì lần migrate sau lỗi trùng bảng
using (var scope = app.Services.CreateScope())
{
    var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
    await khoDbContext.Database.MigrateAsync();
    var addedRoleNames = SeedRole.Seed(khoDbContext);
    var addedPermissionKeys = SeedPermission.Seed(khoDbContext);
    await SeedUser.SeedAsync(khoDbContext, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
        builder.Configuration.GetSection(SeedConst.ADMIN_CONFIG_SECTION).Get<SeedAdminSettings>() ?? new());
    SeedRolePermission.Seed(khoDbContext, addedRoleNames, addedPermissionKeys);
    SeedSigningTemplate.Seed(khoDbContext);
    SeedPackaging.Seed(khoDbContext);
    SeedDocumentType.Seed(khoDbContext);
    SeedBusinessRule.Seed(khoDbContext);
    SeedFormTemplate.Seed(khoDbContext);
}
// Lô đang ký lúc máy chủ tắt không còn runner: đưa về tạm dừng để người dùng ký tiếp
await app.Services.GetRequiredService<ISigningRunService>().RecoverAsync();
#endregion

if (app.Environment.IsDevelopment())
{
    var apiVersionGroupNames = app.Services.GetRequiredService<IApiVersionDescriptionProvider>().ApiVersionDescriptions
        .Select(apiVersionDescription => apiVersionDescription.ApiVersion)
        .Distinct()
        .OrderByDescending(apiVersion => apiVersion)
        .Select(SwaggerDocumentName.BuildApiVersionGroupName)
        .ToList();
    var defaultDocumentName = SwaggerDocumentName.Build(apiVersionGroupNames.First(), SwaggerConstants.ALL);
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        foreach (var apiVersionGroupName in apiVersionGroupNames)
        {
            foreach (var module in SwaggerConstants.DOCUMENTS)
            {
                var documentName = SwaggerDocumentName.Build(apiVersionGroupName, module);
                c.SwaggerEndpoint($"/swagger/{documentName}/swagger.json", documentName.ToUpper());
            }
        }
    });
    app.MapScalarApiReference(options =>
    {
        foreach (var apiVersionGroupName in apiVersionGroupNames)
        {
            foreach (var module in SwaggerConstants.DOCUMENTS)
            {
                var documentName = SwaggerDocumentName.Build(apiVersionGroupName, module);
                options.AddDocument(documentName, documentName.ToUpper(),
                    $"/swagger/{documentName}/swagger.json", isDefault: documentName == defaultDocumentName);
            }
        }
        options.AddPreferredSecuritySchemes("Bearer");
    });
}

// Đứng đầu pipeline để mọi middleware sau thấy IP gốc
app.UseForwardedHeaders();
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture(CultureInfo.InvariantCulture.Name)
    .AddSupportedCultures(CultureInfo.InvariantCulture.Name)
    .AddSupportedUICultures(CultureInfo.InvariantCulture.Name));
app.UseCors(ProgramExtensions.CorsPolicy);
app.UseAuthentication();
app.UseMiddleware<TokenRevocationMiddleware>();
app.UseAuthorization();
// Giới hạn lượt tìm tính theo tài khoản; scheme mặc định là Cookie nên người dùng của JWT chỉ có sau UseAuthorization
app.UseRateLimiter();
// Dashboard Hangfire không có đăng nhập riêng nên chỉ mở khi chạy Development
if (app.Environment.IsDevelopment())
{
    app.UseHangfireBackgroundJobDashboard(false);
}
app.MapControllers();
app.MapSignalRNotificationHub(JwtBearerDefaults.AuthenticationScheme);
app.MapHealthChecks(SystemHealthConst.HEALTH_PATH);

app.Run();
