using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NLog;
using NLog.Web;
using OpenIddict.Abstractions;
using Scalar.AspNetCore;
using sh.be.api.Attributes;
using sh.be.api.Services;
using sh.be.api.Swagger;
using sh.be.api.Worker;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.External.DataReader;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.BackgroundJob;
using sh.be.applications.Base.Interfaces.External.Mail;
using sh.be.applications.Base.Interfaces.External.SignalR;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Base.Interfaces.External.Ai;
using sh.be.applications.Base.Interfaces.External.Cache;
using sh.be.applications.Base.Interfaces.External.Health;
using sh.be.applications.Module.Auth.Implements;
using sh.be.applications.Module.Auth.Interfaces.Services;
using sh.be.applications.Module.Auth.Interfaces.Queries;
using sh.be.applications.Module.Core.Implements;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.applications.Module.Core.Interfaces.Queries;
using sh.be.applications.Module.Core.Jobs;
using sh.be.applications.Module.Construction.Implements;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Construction.Jobs;
using sh.be.applications.Module.DigitalSignature.Implements;
using sh.be.applications.Module.DigitalSignature.Interfaces.Queries;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.applications.Module.DigitalSignature.Jobs;
using sh.be.applications.Module.Packaging.Implements;
using sh.be.applications.Module.Packaging.Interfaces.Queries;
using sh.be.applications.Module.Packaging.Interfaces.Services;
using sh.be.applications.Module.Packaging.Jobs;
using sh.be.applications.Module.Operation.Implements;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.applications.Module.Operation.Interfaces.Services;
using sh.be.applications.Module.Ai.Implements;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.applications.Module.Ai.Jobs;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Entities;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Construction.DocumentFields.Repositories;
using sh.be.domain.Module.Construction.DocumentFields.Services;
using sh.be.domain.Module.Construction.DocumentTypes.Repositories;
using sh.be.domain.Module.Construction.DocumentTypes.Services;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.QaAssignments.Repositories;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.domain.Module.Packaging.Repositories;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.domain.Module.Operation.StaffGroups.Repositories;
using sh.be.domain.Module.Operation.StaffGroups.Services;
using sh.be.domain.Module.Ai.Models.Repositories;
using sh.be.domain.Module.Ai.Models.Services;
using sh.be.domain.Module.Ai.Budgets.Repositories;
using sh.be.domain.Module.Ai.ProjectConfigs.Repositories;
using sh.be.domain.Module.Ai.Prompts.Repositories;
using sh.be.domain.Module.Ai.Prompts.Services;
using sh.be.domain.Module.Ai.Providers.Repositories;
using sh.be.domain.Module.Ai.Providers.Services;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Module.Auth.Queries;
using sh.be.infrastructure.data.Module.Auth.Repositories;
using sh.be.infrastructure.data.Module.Core.Queries;
using sh.be.infrastructure.data.Module.Core.Repositories;
using sh.be.infrastructure.data.Module.Construction.Queries;
using sh.be.infrastructure.data.Module.Construction.Repositories;
using sh.be.infrastructure.data.Module.DigitalSignature.Queries;
using sh.be.infrastructure.data.Module.DigitalSignature.Repositories;
using sh.be.infrastructure.data.Module.Packaging.Queries;
using sh.be.infrastructure.data.Module.Packaging.Repositories;
using sh.be.infrastructure.data.Module.Operation.Queries;
using sh.be.infrastructure.data.Module.Operation.Repositories;
using sh.be.infrastructure.data.Module.Ai.Queries;
using sh.be.infrastructure.data.Module.Ai.Repositories;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.infrastructure.data.Persistence.Seeder;
using sh.be.infrastructure.external.BackgroundJob.Base;
using sh.be.infrastructure.external.BackgroundJob.Implements;
using sh.be.infrastructure.external.Cache.Base;
using sh.be.infrastructure.external.Cache.Implements;
using sh.be.infrastructure.external.Health.Implements;
using sh.be.infrastructure.external.DataReader.Implements;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.infrastructure.external.Mail.Implements;
using sh.be.infrastructure.external.SignalR.Base;
using sh.be.infrastructure.external.SignalR.Implements;
using sh.be.infrastructure.external.Storage.Base;
using sh.be.infrastructure.external.Storage.Implements;
using sh.be.infrastructure.external.Ai.Base;
using sh.be.infrastructure.external.Ai.Implements;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Cache;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Http;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.Constants.Packaging;
using sh.be.shared.Constants.SignalR;
using sh.be.shared.Constants.Swagger;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.Settings;
using System.Globalization;
using System.Net.WebSockets;
using System.Reflection.Metadata;
using System.Text;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
logger.Info("Starting application...");
var builder = WebApplication.CreateBuilder(args);

Console.WriteLine("EnvironmentName => " + builder.Environment.EnvironmentName);


builder.Logging.ClearProviders();
builder.Host.UseNLog();

#region db
string connectionString = builder.Configuration.GetConnectionString("SO_HOA_DB")
    ?? throw new InvalidOperationException("Không tìm thấy connection string \"SO_HOA_DB\" trong appsettings.json");



builder.Services.AddDbContext<ShDbContext>(options =>
{
    options.UseSqlServer(connectionString, options =>
    {
        //options.MigrationsAssembly(typeof(Program).Namespace);
        //options.MigrationsHistoryTable(DbSchemas.TableMigrationsHistory, DbSchemas.Core);
        options.CommandTimeout(600);
    });
    //options.UseOpenIddict(); // Register OpenIddict entities
}, ServiceLifetime.Scoped);
#endregion

#region hangfire
var backgroundJobSettings = builder.Configuration.GetSection(BackgroundJobConst.CONFIG_SECTION).Get<BackgroundJobSettings>() ?? new();
builder.Services.Configure<BackgroundJobSettings>(builder.Configuration.GetSection(BackgroundJobConst.CONFIG_SECTION));
builder.Services.AddHangfireBackgroundJob(connectionString, backgroundJobSettings);
#endregion

#region signalr
builder.Services.AddSignalRNotification();
#endregion

#region redis
builder.Services.AddRedisCache(builder.Configuration.GetConnectionString(RedisConst.CONNECTION_STRING_NAME));
builder.Services.AddSingleton<RedisTokenRevocationExternal>();
builder.Services.AddSingleton<ITokenRevocationExternal>(serviceProvider => serviceProvider.GetRequiredService<RedisTokenRevocationExternal>());
builder.Services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<RedisTokenRevocationExternal>());
#endregion

#region cors
string allowOrigins = builder.Configuration.GetSection("AllowedHosts")!.Value!;
//File.WriteAllText("cors.now.txt", $"CORS: {allowOrigins}");;/'\,
Console.WriteLine($"CORS: {allowOrigins}");
var origins = allowOrigins
    .Split(';')
    .Where(s => !string.IsNullOrWhiteSpace(s))
    .ToArray();
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        ProgramExtensions.CorsPolicy,
        builder =>
        {
            builder
                .SetIsOriginAllowed(origin => origins.Contains(CorsConstants.AnyOrigin) || origins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials()
                .WithExposedHeaders("Content-Disposition");
        }
    );
    options.AddPolicy(SignalRConst.CORS_POLICY, builder =>
    {
        builder
            .SetIsOriginAllowed(origin => origins.Contains(CorsConstants.AnyOrigin) || origins.Contains(origin, StringComparer.OrdinalIgnoreCase))
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});
#endregion
#region identity
// 2. Add Identity
var dataProtectionBuilder = builder.Services.AddDataProtection();
string? dataProtectionKeysPath = builder.Configuration.GetSection("DataProtection:KeysPath").Value;
if (!String.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath)).SetApplicationName("sh.be");
}
builder.Services.AddIdentityCore<AppUser>()

    .AddEntityFrameworkStores<ShDbContext>()
    .AddDefaultTokenProviders();
#endregion

#region mapper
// Build mapper configuration
builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
#endregion

#region auth
string secretKey = builder.Configuration.GetSection("AuthServer:SecretKey").Value!;

builder.Services.Configure<AuthServerSettings>(builder.Configuration.GetSection("AuthServer"));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<GoogleSheetSettings>(builder.Configuration.GetSection("GoogleSheet"));
builder.Services.Configure<S3Settings>(builder.Configuration.GetSection("S3"));
builder.Services.Configure<AiOcrSettings>(builder.Configuration.GetSection(AiOcrConst.CONFIG_SECTION));
builder.Services.Configure<PluginSettings>(builder.Configuration.GetSection(PluginConst.CONFIG_SECTION));
builder.Services.Configure<DigitalSignatureSettings>(builder.Configuration.GetSection(DigitalSignatureConst.CONFIG_SECTION));
builder.Services.Configure<PackagingSettings>(builder.Configuration.GetSection(PackageBuildConst.CONFIG_SECTION));

builder.Services.AddOpenIddict()
    .AddCore(opt =>
    {
        opt.UseEntityFrameworkCore()
           .UseDbContext<ShDbContext>();
    })
    // Register the OpenIddict server components.
    .AddServer(options =>
    {
        // Enable the token endpoint.
        options.SetTokenEndpointUris("connect/token")
            .SetAuthorizationEndpointUris("/connect/authorize")
        ;

        // Enable the client credentials flow.
        options.AllowClientCredentialsFlow()
                .AllowPasswordFlow()
                .AllowRefreshTokenFlow()
                .AllowAuthorizationCodeFlow()
                .RequireProofKeyForCodeExchange()
                ;

        options.AcceptAnonymousClients();
        options.DisableAccessTokenEncryption();

        options.RegisterScopes(OpenIddictConstants.Scopes.OpenId, OpenIddictConstants.Scopes.OfflineAccess, OpenIddictConstants.Scopes.Profile);

        // Register the signing and encryption credentials.
        //options.AddDevelopmentEncryptionCertificate()
        //       .AddDevelopmentSigningCertificate();

        // Development: ephemeral keys (or dev certs if you want)
        options.AddEphemeralEncryptionKey()
               .AddEphemeralSigningKey();

        // ?? Symmetric signing key
        var secret = Encoding.UTF8.GetBytes(secretKey);
        options.AddEncryptionKey(new SymmetricSecurityKey(secret));
        options.AddSigningKey(new SymmetricSecurityKey(secret));

        // Register the ASP.NET Core host and configure the ASP.NET Core options.
        options.UseAspNetCore()
                .EnableAuthorizationEndpointPassthrough()
               .EnableTokenEndpointPassthrough()
               .DisableTransportSecurityRequirement();

        options.AddWebSessionCookies();
    });

builder.Services.AddAuthentication(options =>
{
    //options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
    .AddJwtBearer(
        options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateLifetime = true,        // ? only check exp & nbf
                ClockSkew = TimeSpan.Zero, // no extra leeway

                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                // Symmetric key (HMAC) example
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(secretKey)
                ),

                // ?? Accept both "JWT" and "at+jwt" as token types
                ValidTypes = new[] { "JWT", "at+jwt" }
            };
            options.RequireHttpsMetadata = false;
            options.Events = new JwtBearerEvents
            {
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
                // Chữ ký và hạn đúng chưa đủ: token của phiên đã đăng xuất, hoặc cấp trước khi người dùng bị xoá / đổi mật khẩu / đổi vai trò,
                // bị từ chối như 401; chỉ đọc bản sao RAM nên không thêm độ trễ cho request
                OnTokenValidated = context =>
                {
                    var tokenRevocation = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationExternal>();
                    if (context.SecurityToken is JsonWebToken token && tokenRevocation.IsRevoked(token.Id, token.Subject, token.IssuedAt))
                    {
                        context.Fail(TokenRevocationConst.REVOKED_TOKEN_MESSAGE);
                    }
                    return Task.CompletedTask;
                }
            };
        }
    )
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme);



builder.Services.AddAuthorization();


builder.Services.AddHostedService<AuthWorker>();
builder.Services.AddHostedService<RecurringJobRegistrar>();
#endregion

#region services
// Add other services here
// common
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IRequestContext, HttpRequestContext>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAuthorizationStateProtector, AuthorizationStateProtector>();

// repositories
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IBackgroundTaskRepository, BackgroundTaskRepository>();
builder.Services.AddScoped<IUserNotificationRepository, UserNotificationRepository>();
builder.Services.AddScoped<IDocumentTypeRepository, DocumentTypeRepository>();
builder.Services.AddScoped<IDocumentFieldRepository, DocumentFieldRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IProjectConfigRepository, ProjectConfigRepository>();
builder.Services.AddScoped<IProjectDeadlineNotificationRepository, ProjectDeadlineNotificationRepository>();
builder.Services.AddScoped<ISubmissionRepository, SubmissionRepository>();
builder.Services.AddScoped<IQaSamplingConfigRepository, QaSamplingConfigRepository>();
builder.Services.AddScoped<IQaReviewerModeRepository, QaReviewerModeRepository>();
builder.Services.AddScoped<IQaTicketRepository, QaTicketRepository>();
builder.Services.AddScoped<ITemplateRepository, TemplateRepository>();
builder.Services.AddScoped<ISigningBatchRepository, SigningBatchRepository>();
builder.Services.AddScoped<IPackageSessionRepository, PackageSessionRepository>();
builder.Services.AddScoped<IStaffGroupRepository, StaffGroupRepository>();
builder.Services.AddScoped<IProjectMemberRepository, ProjectMemberRepository>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<IAiProviderRepository, AiProviderRepository>();
builder.Services.AddScoped<IAiModelRepository, AiModelRepository>();
builder.Services.AddScoped<IProjectAiConfigRepository, ProjectAiConfigRepository>();
builder.Services.AddScoped<IProjectAiBudgetRepository, ProjectAiBudgetRepository>();
builder.Services.AddScoped<IAiUsageLogRepository, AiUsageLogRepository>();
builder.Services.AddScoped<IPromptTemplateRepository, PromptTemplateRepository>();
builder.Services.AddScoped<IPromptFieldConfigRepository, PromptFieldConfigRepository>();

// queries
builder.Services.AddScoped<IRoleQuery, RoleQuery>();
builder.Services.AddScoped<IUserQuery, UserQuery>();
builder.Services.AddScoped<IAuditLogQuery, AuditLogQuery>();
builder.Services.AddScoped<IBackgroundTaskQuery, BackgroundTaskQuery>();
builder.Services.AddScoped<INotificationQuery, NotificationQuery>();
builder.Services.AddScoped<IDocumentTypeQuery, DocumentTypeQuery>();
builder.Services.AddScoped<IDocumentFieldQuery, DocumentFieldQuery>();
builder.Services.AddScoped<IDocumentEnumQuery, DocumentEnumQuery>();
builder.Services.AddScoped<IProjectQuery, ProjectQuery>();
builder.Services.AddScoped<IProjectConfigQuery, ProjectConfigQuery>();
builder.Services.AddScoped<IProjectDeadlineQuery, ProjectDeadlineQuery>();
builder.Services.AddScoped<ISubmissionQuery, SubmissionQuery>();
builder.Services.AddScoped<IQaAssignmentQuery, QaAssignmentQuery>();
builder.Services.AddScoped<ITemplateQuery, TemplateQuery>();
builder.Services.AddScoped<ISigningBatchQuery, SigningBatchQuery>();
builder.Services.AddScoped<ISigningSourceQuery, SigningSourceQuery>();
builder.Services.AddScoped<IPackageConfigQuery, PackageConfigQuery>();
builder.Services.AddScoped<IPackageSessionQuery, PackageSessionQuery>();
builder.Services.AddScoped<IStaffGroupQuery, StaffGroupQuery>();
builder.Services.AddScoped<IProjectMemberQuery, ProjectMemberQuery>();
builder.Services.AddScoped<IWageQuery, WageQuery>();
builder.Services.AddScoped<IDashboardQuery, DashboardQuery>();
builder.Services.AddScoped<IDashboardCostQuery, DashboardCostQuery>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IAssignmentQuery, AssignmentQuery>();
builder.Services.AddScoped<IAiProviderQuery, AiProviderQuery>();
builder.Services.AddScoped<IAiUsageQuery, AiUsageQuery>();
builder.Services.AddScoped<IAiModelQuery, AiModelQuery>();
builder.Services.AddScoped<IAiOcrQuery, AiOcrQuery>();
builder.Services.AddScoped<IPromptTemplateQuery, PromptTemplateQuery>();

// domain services
builder.Services.AddScoped<RoleDomainService>();
builder.Services.AddScoped<UserDomainService>();
builder.Services.AddScoped<DocumentTypeDomainService>();
builder.Services.AddScoped<DocumentFieldDomainService>();
builder.Services.AddScoped<ProjectDomainService>();
builder.Services.AddScoped<ProjectConfigDomainService>();
builder.Services.AddScoped<SubmissionDomainService>();
builder.Services.AddScoped<QaAssignmentDomainService>();
builder.Services.AddScoped<StaffGroupDomainService>();
builder.Services.AddScoped<ProjectMemberDomainService>();
builder.Services.AddScoped<AssignmentDomainService>();
builder.Services.AddScoped<AiProviderDomainService>();
builder.Services.AddScoped<AiModelDomainService>();
builder.Services.AddScoped<PromptTemplateDomainService>();

// application services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IBackgroundJobService, BackgroundJobService>();
builder.Services.AddScoped<IBackgroundTaskService, BackgroundTaskService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<NotificationWriter>();
builder.Services.AddScoped<ISignalRService, SignalRService>();
builder.Services.AddScoped<ISystemHealthService, SystemHealthService>();
builder.Services.AddScoped<IDocumentTypeService, DocumentTypeService>();
builder.Services.AddScoped<IDocumentFieldService, DocumentFieldService>();
builder.Services.AddScoped<IDocumentEnumService, DocumentEnumService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IProjectStorageReleaseService, ProjectStorageReleaseService>();
builder.Services.AddScoped<IProjectConfigService, ProjectConfigService>();
builder.Services.AddScoped<IProjectDeadlineService, ProjectDeadlineService>();
builder.Services.AddScoped<ISubmissionService, SubmissionService>();
builder.Services.AddScoped<ISubmissionFileService, SubmissionFileService>();
builder.Services.AddScoped<IQaAssignmentService, QaAssignmentService>();
builder.Services.AddScoped<ITemplateService, TemplateService>();
builder.Services.AddScoped<ISigningBatchService, SigningBatchService>();
builder.Services.AddScoped<ISigningSourceService, SigningSourceService>();
builder.Services.AddScoped<IPluginService, PluginService>();
builder.Services.AddScoped<ISignatureToolService, SignatureToolService>();
builder.Services.AddScoped<SigningBatchZipJob>();
builder.Services.AddScoped<SigningBatchCleanupJob>();
builder.Services.AddScoped<IPackageConfigService, PackageConfigService>();
builder.Services.AddScoped<IPackageSessionService, PackageSessionService>();
builder.Services.AddScoped<IPackageBuildService, PackageBuildService>();
builder.Services.AddScoped<IStaffGroupService, StaffGroupService>();
builder.Services.AddScoped<IProjectMemberService, ProjectMemberService>();
builder.Services.AddScoped<IWageService, WageService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IDashboardCostService, DashboardCostService>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<ISubmissionAssignmentService, SubmissionAssignmentService>();
builder.Services.AddScoped<IAiProviderService, AiProviderService>();
builder.Services.AddScoped<IAiModelService, AiModelService>();
builder.Services.AddScoped<IPromptTemplateService, PromptTemplateService>();
builder.Services.AddScoped<IAiOcrService, AiOcrService>();
builder.Services.AddScoped<IProjectAiConfigService, ProjectAiConfigService>();
builder.Services.AddScoped<IProjectAiBudgetService, ProjectAiBudgetService>();
builder.Services.AddSingleton<ISigningRunner, SigningRunner>();

// jobs
builder.Services.AddScoped<ProjectDeadlineJob>();
builder.Services.AddScoped<SubmissionExportCleanupJob>();
builder.Services.AddScoped<PackageSessionCleanupJob>();
builder.Services.AddScoped<BackgroundTaskJob>();
builder.Services.AddScoped<BackgroundTaskWatchdogJob>();
builder.Services.AddScoped<BackgroundTaskCleanupJob>();
builder.Services.AddScoped<QaReturnedDailyNotificationJob>();
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SubmissionImportBackgroundTaskHandler>(BackgroundTaskConst.KIND_SUBMISSION_IMPORT);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SubmissionExportBackgroundTaskHandler>(BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, SubmissionExportBackgroundTaskHandler>(BackgroundTaskConst.KIND_SUBMISSION_EXPORT_SHEET);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, AiOcrProjectBackgroundTaskHandler>(BackgroundTaskConst.KIND_AI_OCR_PROJECT);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, PackageVerifyBackgroundTaskHandler>(BackgroundTaskConst.KIND_PACKAGE_VERIFY);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, PackageBuildBackgroundTaskHandler>(BackgroundTaskConst.KIND_PACKAGE_BUILD);
builder.Services.AddKeyedScoped<IBackgroundTaskHandler, ProjectStorageReleaseBackgroundTaskHandler>(BackgroundTaskConst.KIND_PROJECT_STORAGE_RELEASE);
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddKeyedScoped<IBackgroundTaskHandler, DevDelayBackgroundTaskHandler>(BackgroundTaskConst.KIND_DEV_DELAY);
}

// third-party services
builder.Services.AddScoped<IMailExternal, MailExternal>();
builder.Services.AddScoped<IDataReaderExternal, GoogleSheetReaderExternal>();
builder.Services.AddScoped<IExcelReaderExternal, ExcelReaderExternal>();
builder.Services.AddScoped<IExcelExternal, ExcelExternal>();
builder.Services.AddScoped<IPdfExternal, PdfExternal>();
builder.Services.AddScoped<IPackageFileInspectExternal, PackageFileInspectExternal>();
builder.Services.AddScoped<IGoogleSheetExternal, GoogleSheetExternal>();
builder.Services.AddScoped<IFileDownloadExternal, HttpFileDownloadExternal>();
builder.Services.AddScoped<IFileStorageExternal, S3FileStorageExternal>();
builder.Services.AddScoped<ISampleFileExternal, SampleFileExternal>();
builder.Services.AddScoped<IPackageArchiveExternal, PackageArchiveExternal>();
builder.Services.AddScoped<IPluginSetupExternal, PluginSetupExternal>();
builder.Services.AddSingleton<IRevocationExternal, RevocationExternal>();
builder.Services.AddSingleton<ISignatureValidatorExternal, SignatureValidatorExternal>();
builder.Services.AddSingleton<ICertificateValidatorExternal, CertificateValidatorExternal>();
builder.Services.AddSingleton<ISigningQueueExternal, SigningQueueExternal>();
builder.Services.AddSingleton<IPdfSignerExternal, PdfSignerExternal>();
builder.Services.AddSingleton<ITimestampExternal, TimestampExternal>();
builder.Services.AddSingleton<ISigningEvidenceExternal, SigningEvidenceExternal>();
builder.Services.AddScoped<IBackgroundJobExternal, HangfireBackgroundJobExternal>();
builder.Services.AddSingleton<ISignalRExternal, SignalRExternal>();
builder.Services.AddSingleton<ISecretProtectorExternal, DataProtectionSecretProtectorExternal>();
builder.Services.AddSingleton<IAiOcrExternal, AiOcrExternal>();
builder.Services.AddSingleton<IAiCallGateExternal, RedisAiCallGateExternal>();
#endregion


builder.Services.AddHttpClient();
builder.Services.Configure<FileDownloadSettings>(builder.Configuration.GetSection(HttpConst.FILE_DOWNLOAD_CONFIG_SECTION));
builder.Services.AddHttpClient(HttpConst.FILE_DOWNLOAD_HTTP_CLIENT_NAME).ConfigurePrimaryHttpMessageHandler(serviceProvider =>
{
    var s3Url = serviceProvider.GetRequiredService<IOptions<S3Settings>>().Value.Url;
    var trustedHosts = serviceProvider.GetRequiredService<IOptions<FileDownloadSettings>>().Value.AllowedPrivateHosts.ToList();
    if (Uri.TryCreate(s3Url, UriKind.Absolute, out var s3Uri))
    {
        trustedHosts.Add(s3Uri.Host);
    }
    return HttpFileDownloadExternal.CreateHandler(trustedHosts);
});
builder.Services.AddHttpClient(AiOcrConst.HTTP_CLIENT_NAME, (serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<AiOcrSettings>>().Value;
    client.BaseAddress = new Uri(settings.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
});
builder.Services.AddHttpClient(TimestampConst.HTTP_CLIENT_NAME, client => client.Timeout = TimeSpan.FromSeconds(TimestampConst.TIMEOUT_SECONDS));
builder.Services.AddHttpClient(RevocationConst.HTTP_CLIENT_NAME, client => client.Timeout = TimeSpan.FromSeconds(RevocationConst.TIMEOUT_SECONDS));
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers(o =>
{
    o.Conventions.Add(new ModuleGroupConvention());
    o.Conventions.Add(new DevelopmentOnlyConvention(builder.Environment.IsDevelopment()));
});
// DB bắt buộc nên lỗi là Unhealthy (/health trả 503); kho file và tác vụ nền chỉ làm hỏng một phần chức năng nên Degraded
builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>(SystemHealthConst.DATABASE_CHECK_NAME, HealthStatus.Unhealthy, timeout: TimeSpan.FromSeconds(SystemHealthConst.CHECK_TIMEOUT_SECONDS))
    .AddCheck<S3HealthCheck>(SystemHealthConst.STORAGE_CHECK_NAME, HealthStatus.Degraded, timeout: TimeSpan.FromSeconds(SystemHealthConst.CHECK_TIMEOUT_SECONDS))
    .AddCheck<HangfireHealthCheck>(SystemHealthConst.BACKGROUND_JOB_CHECK_NAME, HealthStatus.Degraded, timeout: TimeSpan.FromSeconds(SystemHealthConst.CHECK_TIMEOUT_SECONDS))
    .AddCheck<AiOcrHealthCheck>(SystemHealthConst.AI_OCR_CHECK_NAME, HealthStatus.Degraded, timeout: TimeSpan.FromSeconds(SystemHealthConst.CHECK_TIMEOUT_SECONDS));
builder.Services.AddSingleton<ISystemHealthExternal, SystemHealthExternal>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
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
    //c.SwaggerDoc("v1", new() { Title = "My API", Version = "v1" });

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
    //c.OperationFilter<ModuleTagOperationFiltor>();

    c.DocumentFilter<ModuleTagGroupDocumentFilter>();

    // 🔑 Add Bearer JWT Security Definition
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter 'Bearer' [space] and then your valid token.\r\n\r\nExample: \"Bearer eyJhbGciOiJIUzI1NiIs...\"",
    });

    // 🔐 Add Security Requirement (apply globally to all endpoints)
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

var app = builder.Build();


#region Seed data
// Run seeding inside scope
using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    var shDbContext = scope.ServiceProvider.GetRequiredService<ShDbContext>();

    await SeedRole.SeedAsync(shDbContext);
    await SeedPermission.SeedAsync(shDbContext);
    await SeedUser.SeedAsync(shDbContext,userManager);
    await SeedRolePermission.SeedAsync(shDbContext);
    await SeedPackaging.SeedAsync(shDbContext);
    await SeedSigningTemplate.SeedAsync(shDbContext);
}
await app.Services.GetRequiredService<ISigningRunner>().RecoverAsync();
#endregion


// Configure the HTTP request pipeline.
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

app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture(CultureInfo.InvariantCulture.Name)
    .AddSupportedCultures(CultureInfo.InvariantCulture.Name)
    .AddSupportedUICultures(CultureInfo.InvariantCulture.Name));

app.UseCors(ProgramExtensions.CorsPolicy);
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireBackgroundJobDashboard(!app.Environment.IsDevelopment());

app.MapControllers();
app.MapSignalRNotificationHub(JwtBearerDefaults.AuthenticationScheme);


app.MapHealthChecks("/health");
app.Run();


