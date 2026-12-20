using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.applications.Module.Category.Dtos.FormTemplate;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using FormTemplateEntity = kho.be.domain.Module.Category.Entities.FormTemplate;

namespace kho.be.applications.Module.Category.Implements
{
    public class FormTemplateService : BaseService, IFormTemplateService
    {
        private readonly IFormTemplatePdfExternal _formTemplatePdfExternal;

        public FormTemplateService(KhoDbContext khoDbContext, IMapper mapper, ILogger<FormTemplateService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFormTemplatePdfExternal formTemplatePdfExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _formTemplatePdfExternal = formTemplatePdfExternal;
        }

        // Danh sách biểu mẫu theo thứ tự định nghĩa (mẫu TT05 trước), tìm theo mã / tên, lọc nguồn, nghiệp vụ.
        // Chỉ 11 dòng nên sắp và phân trang trong bộ nhớ
        public PagingResult<GetListFormTemplateDto> FindPaging(FindPagingFormTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var order = FormTemplateConst.DEFINITIONS.Select(d => d.Code).ToList();
            var templates = _khoDbContext.FormTemplates
                .Where(t => (string.IsNullOrEmpty(dto.Keyword) || t.Code.Contains(dto.Keyword) || t.Name.Contains(dto.Keyword))
                    && (dto.Source == null || t.Source == dto.Source)
                    && (string.IsNullOrEmpty(dto.Module) || t.Module == dto.Module))
                .ToList()
                .OrderBy(t => order.IndexOf(t.Code))
                .ToList();
            var page = templates.AsQueryable().Paging(dto);
            return new PagingResult<GetListFormTemplateDto>
            {
                Items = page.Select(t => ToListDto(t, new GetListFormTemplateDto())).ToList(),
                TotalItems = templates.Count,
            };
        }

        // Chi tiết biểu mẫu: ô chữ sửa được (2 ô mẫu TT05, 4 ô mẫu kho soạn) và trường số liệu tự điền
        public FindFormTemplateByCodeDto FindByCode(string code)
        {
            var template = GetTemplate(code);
            var values = ReadTextValues(template);
            var result = ToListDto(template, new FindFormTemplateByCodeDto());
            result.TextFields = FormTemplateConst.TextKeysOf(template.Code, template.Source)
                .Select(k => new ViewFormTextFieldDto { Key = k, Label = FormTemplateConst.TEXT_LABELS[k], Value = values.GetValueOrDefault(k, string.Empty) })
                .ToList();
            result.DataFields = (FormTemplateConst.Find(template.Code)?.DataFields ?? [])
                .Select(f => new ViewFormDataFieldDto { Name = f.Name, Columns = f.Columns?.ToList() })
                .ToList();
            return result;
        }

        // Sửa ô chữ: gửi đủ các ô của mẫu, không ô lạ, không trống, mỗi ô tối đa 200 ký tự; nhật ký cũ → mới
        public void UpdateTexts(string code, UpdateFormTemplateTextsDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateTexts)} code={code} dto={JsonSerializer.Serialize(dto)}");
            var template = GetTemplate(code);
            var keys = FormTemplateConst.TextKeysOf(template.Code, template.Source);
            var newValues = NormalizeTexts(keys, dto.TextValues ?? []);
            if (keys.Any(k => string.IsNullOrEmpty(newValues.GetValueOrDefault(k))))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFormTextRequired);
            }
            var oldValues = ReadTextValues(template);
            var changes = keys.Where(k => oldValues.GetValueOrDefault(k) != newValues[k])
                .Select(k => String.Format(FormTemplateConst.AUDIT_TEXT_CHANGE_FORMAT, FormTemplateConst.TEXT_LABELS[k], oldValues.GetValueOrDefault(k), newValues[k]))
                .ToList();
            // Không đổi ô nào thì không ghi gì, tránh dòng nhật ký rỗng
            if (changes.Count == 0)
            {
                return;
            }
            template.TextValuesJson = AuditLogUtils.ToJson(keys.ToDictionary(k => k, k => newValues[k]))!;
            template.ModifiedBy = getCurrentUserId();
            template.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_FORM_TEMPLATE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(FormTemplateConst.AUDIT_UPDATE_TEXTS_FORMAT, template.Code, String.Join(FormTemplateConst.AUDIT_CHANGE_SEPARATOR, changes)),
                new { template.Code, TextValues = oldValues }, new { template.Code, TextValues = newValues });
            _khoDbContext.SaveChanges();
        }

        // Xem trước: ô chữ đang sửa (chưa lưu) đè giá trị đã lưu, ô để trống in {{khoá}}; trường số liệu dùng dữ liệu mẫu hoặc in {{TenTruong}}
        public byte[] Preview(string code, PreviewFormTemplateDto dto)
        {
            _logger.LogInformation($"{nameof(Preview)} code={code} dto={JsonSerializer.Serialize(dto)}");
            var template = GetTemplate(code);
            var values = ReadTextValues(template);
            if (dto.TextValues != null)
            {
                foreach (var (key, value) in NormalizeTexts(FormTemplateConst.TextKeysOf(template.Code, template.Source), dto.TextValues))
                {
                    values[key] = value;
                }
            }
            return _formTemplatePdfExternal.Render(template.Code, values,
                dto.WithSampleData ? FormTemplateConst.SAMPLE_DATA : new Dictionary<string, object?>(), preview: true);
        }

        // Dựng PDF với ô chữ đã lưu và dữ liệu thật, cho các luồng thu nộp / bảo quản / huỷ gọi
        public byte[] Render(string code, IReadOnlyDictionary<string, object?> data)
        {
            var template = GetTemplate(code);
            return _formTemplatePdfExternal.Render(template.Code, ReadTextValues(template), data, preview: false);
        }

        // Như Render, ra DOCX để sửa tiếp trong Word
        public byte[] RenderDocx(string code, IReadOnlyDictionary<string, object?> data)
        {
            var template = GetTemplate(code);
            return _formTemplatePdfExternal.RenderDocx(template.Code, ReadTextValues(template), data);
        }

        private FormTemplateEntity GetTemplate(string code)
        {
            return _khoDbContext.FormTemplates.FirstOrDefault(t => t.Code == code)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorFormTemplateNotFound);
        }

        private static Dictionary<string, string> ReadTextValues(FormTemplateEntity template)
        {
            return string.IsNullOrEmpty(template.TextValuesJson)
                ? []
                : JsonSerializer.Deserialize<Dictionary<string, string>>(template.TextValuesJson) ?? [];
        }

        // Cắt khoảng trắng hai đầu; ô không thuộc mẫu hoặc dài quá giới hạn thì từ chối cả lượt
        private static Dictionary<string, string> NormalizeTexts(IReadOnlyList<string> keys, Dictionary<string, string> textValues)
        {
            var result = new Dictionary<string, string>();
            foreach (var (key, value) in textValues)
            {
                if (!keys.Contains(key))
                {
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFormTextKeyInvalid);
                }
                var trimmed = value?.Trim() ?? string.Empty;
                if (trimmed.Length > FormTemplateConst.TEXT_VALUE_MAX_LENGTH)
                {
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFormTextTooLong);
                }
                result[key] = trimmed;
            }
            return result;
        }

        private static T ToListDto<T>(FormTemplateEntity template, T dto) where T : GetListFormTemplateDto
        {
            dto.Code = template.Code;
            dto.Name = template.Name;
            dto.Source = template.Source;
            dto.SourceName = FormTemplateConst.SOURCE_NAMES.GetValueOrDefault(template.Source, string.Empty);
            dto.Module = template.Module;
            dto.ModuleName = FormTemplateConst.MODULE_NAMES.GetValueOrDefault(template.Module, template.Module);
            dto.Basis = template.Basis;
            dto.ModifiedDate = template.ModifiedDate ?? template.CreatedDate;
            return dto;
        }
    }
}
