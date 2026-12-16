using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.DigitalSignature.Dtos.Template;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.DigitalSignature.Implements
{
    public class TemplateService : BaseService, ITemplateService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ISampleFileExternal _sampleFileExternal;

        public TemplateService(KhoDbContext khoDbContext, IMapper mapper, ILogger<TemplateService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, ISampleFileExternal sampleFileExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _sampleFileExternal = sampleFileExternal;
        }

        // Phân trang mẫu chữ ký, tìm theo tên, mới nhất trước; ảnh trả link ký sẵn vì lưu riêng tư
        public PagingResult<GetListTemplateDto> FindPaging(FindPagingTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from t in _khoDbContext.Templates.AsNoTracking()
                        join u in _khoDbContext.Users on t.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where string.IsNullOrEmpty(dto.Keyword) || t.Name.Contains(dto.Keyword)
                        orderby t.CreatedDate descending, t.Id descending
                        select new
                        {
                            Item = new GetListTemplateDto
                            {
                                Id = t.Id,
                                Name = t.Name,
                                Description = t.Description,
                                Kind = t.Kind,
                                CreatedByName = u == null ? null : (u.FullName != "" ? u.FullName : u.UserName),
                                CreatedDate = t.CreatedDate,
                                ModifiedDate = t.ModifiedDate,
                            },
                            t.StampImageObjectKey,
                            t.WetSignatureImageObjectKey,
                        };
            var rows = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var row in rows)
            {
                row.Item.StampImageUrl = GetImageUrl(row.StampImageObjectKey);
                row.Item.WetSignatureImageUrl = GetImageUrl(row.WetSignatureImageObjectKey);
            }
            return new PagingResult<GetListTemplateDto> { Items = rows.Select(r => r.Item).ToList(), TotalItems = total };
        }

        // Chi tiết mẫu chữ ký kèm các khối đặt trên trang
        public FindTemplateByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var template = _khoDbContext.Templates.AsNoTracking().FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotFound);
            var positions = _khoDbContext.TemplatePositions.AsNoTracking()
                .Where(tp => tp.TemplateId == id)
                .OrderBy(tp => tp.Kind)
                .ThenBy(tp => tp.Id)
                .Select(tp => new TemplatePositionDto
                {
                    Kind = tp.Kind,
                    PageNumber = tp.PageNumber,
                    XRatio = tp.XRatio,
                    YRatio = tp.YRatio,
                    WidthRatio = tp.WidthRatio,
                    HeightRatio = tp.HeightRatio,
                })
                .ToList();
            return new FindTemplateByIdDto
            {
                Id = template.Id,
                Name = template.Name,
                Description = template.Description,
                Kind = template.Kind,
                SigningReason = template.SigningReason,
                SigningLocation = template.SigningLocation,
                StampImageUrl = GetImageUrl(template.StampImageObjectKey),
                WetSignatureImageUrl = GetImageUrl(template.WetSignatureImageObjectKey),
                IsShowDigitalSignature = template.IsShowDigitalSignature,
                IsDigitalSignatureInImage = template.IsDigitalSignatureInImage,
                AllowSigningSignedPdf = template.AllowSigningSignedPdf,
                StampIntensity = template.StampIntensity,
                WetSignatureIntensity = template.WetSignatureIntensity,
                WetSignatureStrokeWidth = template.WetSignatureStrokeWidth,
                DigitalSignatureColor = template.DigitalSignatureColor,
                WetSignatureColor = template.WetSignatureColor,
                DigitalSignatureFont = template.DigitalSignatureFont,
                DigitalSignatureFontSize = template.DigitalSignatureFontSize,
                CreatedDate = template.CreatedDate,
                ModifiedDate = template.ModifiedDate,
                Positions = positions,
            };
        }

        // File PDF mẫu để đặt khối chữ ký trên màn cấu hình
        public ExportFileDto GetSampleFile()
        {
            _logger.LogInformation($"{nameof(GetSampleFile)}");
            return _sampleFileExternal.ReadSigningSampleFile();
        }

        // Tạo mẫu chữ ký; mẫu TT05 lưu luôn khối chữ ký cố định nên cần Id mẫu trước, 2 lần lưu chung một transaction
        public FindTemplateByIdDto Create(CreateTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            if (!TemplateConst.KINDS.Contains(dto.Kind))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidTemplateKind);
            }
            var template = new Template
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                Kind = dto.Kind,
            };

            using var transaction = _khoDbContext.Database.BeginTransaction();
            _khoDbContext.Templates.Add(template);
            AddAuditLog(AuditLogConstants.ACTION_TEMPLATE_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo mẫu chữ ký {template.Name}",
                null, new { template.Name, template.Description, template.Kind });
            _khoDbContext.SaveChanges();
            if (template.Kind == TemplateConst.KIND_ARCHIVE)
            {
                _khoDbContext.TemplatePositions.Add(CreateArchiveSignaturePosition(template.Id));
                _khoDbContext.SaveChanges();
            }
            transaction.Commit();

            return FindById(template.Id);
        }

        // Đổi tên mẫu chữ ký
        public void Update(int id, UpdateTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} id={id}, dto={JsonSerializer.Serialize(dto)}");
            var template = FindTemplate(id);
            var oldData = new { template.Id, template.Name };

            template.Name = dto.Name.Trim();
            template.ModifiedBy = getCurrentUserId();
            template.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_TEMPLATE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật mẫu chữ ký {template.Name}",
                oldData, new { template.Id, template.Name });
            _khoDbContext.SaveChanges();
        }

        // Lưu cấu hình ký: thay toàn bộ khối trên trang (xoá cứng dòng cũ nên cần transaction), đổi ảnh rồi xoá ảnh cũ không còn dùng
        public async Task<FindTemplateByIdDto> UpdateConfig(int id, UpdateConfigTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateConfig)} id={id}, positionCount={dto.Positions.Count}");
            var template = FindTemplate(id);
            var oldData = ToConfigAuditData(template);
            var oldImageObjectKeys = new[] { template.StampImageObjectKey, template.WetSignatureImageObjectKey };
            var isArchive = template.Kind == TemplateConst.KIND_ARCHIVE;

            ApplyConfig(template, dto);
            var positions = dto.Positions
                .Where(p => !isArchive || p.Kind != TemplatePositionConst.DIGITAL_SIGNATURE)
                .Select(p => CreatePosition(id, p.Kind, p.PageNumber, p.XRatio, p.YRatio, p.WidthRatio, p.HeightRatio))
                .ToList();
            if (isArchive)
            {
                positions.Add(CreateArchiveSignaturePosition(id));
            }
            await ChangeImagesAsync(template, dto);

            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                _khoDbContext.TemplatePositions.IgnoreQueryFilters().Where(tp => tp.TemplateId == id).ExecuteDelete();
                _khoDbContext.TemplatePositions.AddRange(positions);
                AddAuditLog(AuditLogConstants.ACTION_TEMPLATE_UPDATE_CONFIG, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật cấu hình mẫu chữ ký {template.Name}",
                    oldData, ToConfigAuditData(template));
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            var currentImageObjectKeys = new[] { template.StampImageObjectKey, template.WetSignatureImageObjectKey }.OfType<string>();
            foreach (var objectKey in oldImageObjectKeys.OfType<string>().Except(currentImageObjectKeys))
            {
                await _fileStorageExternal.DeleteAsync(objectKey);
            }
            return FindById(id);
        }

        // Xoá mềm mẫu và các khối của mẫu, rồi xoá ảnh trên kho file
        public async Task Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)} id={id}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var template = FindTemplate(id);
            var positions = _khoDbContext.TemplatePositions.Where(tp => tp.TemplateId == id).ToList();

            template.Deleted = true;
            template.StampImageObjectKey = null;
            template.WetSignatureImageObjectKey = null;
            foreach (var position in positions)
            {
                position.Deleted = true;
            }
            template.ModifiedBy = currentUserId;
            template.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_TEMPLATE_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa mẫu chữ ký {template.Name}",
                new { template.Id, template.Name }, null);
            _khoDbContext.SaveChanges();

            await _fileStorageExternal.DeleteByPrefixAsync(BuildImageObjectKeyPrefix(id));
        }

        private Template FindTemplate(int id)
        {
            return _khoDbContext.Templates.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotFound);
        }

        // Kẹp cường độ / nét / cỡ chữ vào khoảng cho phép, màu sai định dạng về mặc định, font ngoài danh sách về Times New Roman
        private void ApplyConfig(Template template, UpdateConfigTemplateDto dto)
        {
            template.SigningReason = dto.SigningReason;
            template.SigningLocation = dto.SigningLocation;
            template.IsShowDigitalSignature = dto.IsShowDigitalSignature;
            template.IsDigitalSignatureInImage = dto.IsDigitalSignatureInImage;
            template.AllowSigningSignedPdf = dto.AllowSigningSignedPdf;
            template.StampIntensity = Math.Clamp(dto.StampIntensity, TemplateConst.MIN_INTENSITY, TemplateConst.MAX_INTENSITY);
            template.WetSignatureIntensity = Math.Clamp(dto.WetSignatureIntensity, TemplateConst.MIN_INTENSITY, TemplateConst.MAX_INTENSITY);
            template.WetSignatureStrokeWidth = Math.Clamp(dto.WetSignatureStrokeWidth, TemplateConst.MIN_STROKE_WIDTH, TemplateConst.MAX_STROKE_WIDTH);
            template.DigitalSignatureColor = NormalizeColor(dto.DigitalSignatureColor) ?? TemplateConst.DEFAULT_DIGITAL_SIGNATURE_COLOR;
            template.WetSignatureColor = NormalizeColor(dto.WetSignatureColor);
            template.DigitalSignatureFont = TemplateConst.DIGITAL_SIGNATURE_FONTS
                .FirstOrDefault(font => string.Equals(font, dto.DigitalSignatureFont?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT;
            template.DigitalSignatureFontSize = Math.Clamp(dto.DigitalSignatureFontSize,
                TemplateConst.MIN_DIGITAL_SIGNATURE_FONT_SIZE, TemplateConst.MAX_DIGITAL_SIGNATURE_FONT_SIZE);
            if (template.Kind == TemplateConst.KIND_ARCHIVE)
            {
                // Tài liệu lưu trữ: dòng chữ ký số cố định chữ đen Times New Roman 10, không đặt chữ ký số vào ảnh
                template.IsShowDigitalSignature = true;
                template.IsDigitalSignatureInImage = false;
                template.DigitalSignatureColor = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_COLOR;
                template.DigitalSignatureFont = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT;
                template.DigitalSignatureFontSize = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE;
            }
            template.ModifiedBy = getCurrentUserId();
            template.ModifiedDate = GetVietnamTime();
        }

        // Ảnh mới đẩy lên kho file riêng tư; không gửi ảnh mà bật cờ xoá thì bỏ ảnh khỏi mẫu
        private async Task ChangeImagesAsync(Template template, UpdateConfigTemplateDto dto)
        {
            EnsureValidImage(dto.StampImage);
            EnsureValidImage(dto.WetSignatureImage);

            if (dto.StampImage != null)
            {
                template.StampImageObjectKey = await UploadImageAsync(template.Id, TemplateConst.STAMP_IMAGE_NAME, dto.StampImage);
            }
            else if (dto.IsRemoveStampImage)
            {
                template.StampImageObjectKey = null;
            }

            if (dto.WetSignatureImage != null)
            {
                template.WetSignatureImageObjectKey = await UploadImageAsync(template.Id, TemplateConst.WET_SIGNATURE_IMAGE_NAME, dto.WetSignatureImage);
            }
            else if (dto.IsRemoveWetSignatureImage)
            {
                template.WetSignatureImageObjectKey = null;
            }
        }

        private static void EnsureValidImage(IFormFile? image)
        {
            if (image != null
                && (image.Length <= 0
                    || image.Length > TemplateConst.MAX_IMAGE_BYTES
                    || !TemplateConst.IMAGE_EXTENSIONS.Contains(Path.GetExtension(image.FileName).ToLowerInvariant())))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidTemplateImage);
            }
        }

        private async Task<string> UploadImageAsync(int templateId, string imageName, IFormFile image)
        {
            var objectKey = $"{BuildImageObjectKeyPrefix(templateId)}{imageName}{Path.GetExtension(image.FileName).ToLowerInvariant()}";
            await using var content = image.OpenReadStream();
            await _fileStorageExternal.UploadPrivateAsync(content, objectKey, image.ContentType);
            return objectKey;
        }

        private string? GetImageUrl(string? objectKey)
        {
            return objectKey == null
                ? null
                : _fileStorageExternal.GetTemporaryUrl(objectKey, Path.GetFileName(objectKey), TimeSpan.FromMinutes(TemplateConst.IMAGE_URL_MINUTES), true);
        }

        private static string BuildImageObjectKeyPrefix(int templateId)
        {
            return $"{TemplateConst.IMAGE_OBJECT_KEY_PREFIX}/{templateId}/";
        }

        // Khối phải nằm trọn trong trang và có kích thước khác 0
        private static TemplatePosition CreatePosition(int templateId, int kind, int pageNumber, double xRatio, double yRatio, double widthRatio, double heightRatio)
        {
            if (!TemplatePositionConst.KINDS.Contains(kind))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidTemplatePositionKind);
            }
            if (pageNumber < 1
                || widthRatio <= 0 || heightRatio <= 0
                || xRatio < 0 || yRatio < 0
                || xRatio + widthRatio > 1
                || yRatio + heightRatio > 1)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplatePositionOutOfPage);
            }
            return new TemplatePosition
            {
                TemplateId = templateId,
                Kind = kind,
                PageNumber = pageNumber,
                XRatio = xRatio,
                YRatio = yRatio,
                WidthRatio = widthRatio,
                HeightRatio = heightRatio,
            };
        }

        // Tài liệu lưu trữ: khối chữ ký số duy nhất ở góc trên bên phải trang đầu
        private static TemplatePosition CreateArchiveSignaturePosition(int templateId)
        {
            return CreatePosition(templateId, TemplatePositionConst.DIGITAL_SIGNATURE, TemplateConst.ARCHIVE_SIGNATURE_PAGE,
                TemplateConst.ARCHIVE_SIGNATURE_X_RATIO, TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO,
                TemplateConst.ARCHIVE_SIGNATURE_WIDTH_RATIO, TemplateConst.ARCHIVE_SIGNATURE_HEIGHT_RATIO);
        }

        private static string? NormalizeColor(string? color)
        {
            var value = color?.Trim() ?? String.Empty;
            if (value.Length == 0)
            {
                return null;
            }
            if (!value.StartsWith('#'))
            {
                value = "#" + value;
            }
            return Regex.IsMatch(value, TemplateConst.COLOR_PATTERN) ? value.ToUpperInvariant() : null;
        }

        private static object ToConfigAuditData(Template template)
        {
            return new
            {
                template.Id,
                template.SigningReason,
                template.SigningLocation,
                template.StampImageObjectKey,
                template.WetSignatureImageObjectKey,
                template.IsShowDigitalSignature,
                template.IsDigitalSignatureInImage,
                template.AllowSigningSignedPdf,
                template.StampIntensity,
                template.WetSignatureIntensity,
                template.WetSignatureStrokeWidth,
                template.DigitalSignatureColor,
                template.WetSignatureColor,
                template.DigitalSignatureFont,
                template.DigitalSignatureFontSize,
            };
        }
    }
}
