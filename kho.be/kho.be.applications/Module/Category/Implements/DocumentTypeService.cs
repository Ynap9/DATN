using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Category.Dtos.DocumentType;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Category.Implements
{
    public class DocumentTypeService : BaseService, IDocumentTypeService
    {
        private static readonly Regex FieldCodeRegex = new(DocumentTypeConst.FIELD_CODE_PATTERN, RegexOptions.Compiled);

        public DocumentTypeService(KhoDbContext khoDbContext, IMapper mapper, ILogger<DocumentTypeService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Phân trang loại văn bản, tìm theo mã / tên, kèm số trường TT05 / nội bộ và số trường bật cờ
        public PagingResult<GetListDocumentTypeDto> FindPaging(FindPagingDocumentTypeDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from t in _khoDbContext.DocumentTypes
                        where string.IsNullOrEmpty(dto.Keyword) || t.Code.Contains(dto.Keyword) || t.Name.Contains(dto.Keyword)
                        orderby t.SortOrder
                        select new GetListDocumentTypeDto
                        {
                            Id = t.Id,
                            Code = t.Code,
                            Name = t.Name,
                            Tt05FieldCount = _khoDbContext.DocumentFields.Count(f => f.DocumentTypeId == t.Id && f.Source == DocumentTypeConst.SOURCE_TT05),
                            InternalFieldCount = _khoDbContext.DocumentFields.Count(f => f.DocumentTypeId == t.Id && f.Source == DocumentTypeConst.SOURCE_INTERNAL),
                            AllowEditCount = _khoDbContext.DocumentFields.Count(f => f.DocumentTypeId == t.Id && f.AllowEdit),
                            SearchableCount = _khoDbContext.DocumentFields.Count(f => f.DocumentTypeId == t.Id && f.Searchable),
                            // Số văn bản lưu trữ của loại, chỉ tính văn bản của hồ sơ Đang lưu
                            DocumentCount = (from x in _khoDbContext.ArchiveDocuments
                                             join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                                             where x.DocumentTypeId == t.Id && d.Status == ArchiveConst.STATUS_ACTIVE
                                             select x.Id).Count(),
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<GetListDocumentTypeDto> { Items = items, TotalItems = total };
        }

        // Chi tiết loại văn bản kèm danh sách trường theo thứ tự
        public FindDocumentTypeByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var documentType = _khoDbContext.DocumentTypes.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorDocumentTypeNotFound);
            return new FindDocumentTypeByIdDto
            {
                Id = documentType.Id,
                Code = documentType.Code,
                Name = documentType.Name,
                Fields = FindFields(id),
            };
        }

        // Trường của một loại theo thứ tự; kiểu / độ dài / nhóm mã / bắt buộc của trường TT05 lấy từ lược đồ đóng gói. Màn loại văn bản, lọc văn bản và màn sửa văn bản dùng
        public List<ViewDocumentFieldDto> FindFields(int documentTypeId)
        {
            _logger.LogInformation($"{nameof(FindFields)} documentTypeId={documentTypeId}");
            var schemaFields = FindSchemaTextFields().ToDictionary(f => f.ElementName);
            return _khoDbContext.DocumentFields
                .Where(f => f.DocumentTypeId == documentTypeId)
                .OrderBy(f => f.SortOrder)
                .ToList()
                .Select(f =>
                {
                    var schemaField = f.Source == DocumentTypeConst.SOURCE_TT05 ? schemaFields.GetValueOrDefault(f.Code) : null;
                    return new ViewDocumentFieldDto
                    {
                        Id = f.Id,
                        Code = f.Code,
                        Label = f.Label,
                        Source = f.Source,
                        DataType = schemaField?.DataType ?? f.DataType,
                        MaxLength = schemaField != null ? schemaField.MaxLength : f.MaxLength,
                        CodeGroup = schemaField?.CodeGroup,
                        Requirement = schemaField?.Requirement,
                        AllowEdit = f.AllowEdit,
                        ShowOnTable = f.ShowOnTable,
                        Searchable = f.Searchable,
                        SortOrder = f.SortOrder,
                        CanEditFlagAllowEdit = !DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS.Contains(f.Code),
                    };
                })
                .ToList();
        }

        // Trường TT05 chung mọi loại: tên hiển thị của loại 01, lọc được khi ít nhất một loại bật Tìm kiếm. Bộ lọc văn bản lưu trữ và màn sửa văn bản dùng
        public List<ViewCommonFieldDto> FindCommonFields()
        {
            _logger.LogInformation($"{nameof(FindCommonFields)}");
            var schemaFields = FindSchemaTextFields();
            var fields = (from f in _khoDbContext.DocumentFields
                          join t in _khoDbContext.DocumentTypes on f.DocumentTypeId equals t.Id
                          where f.Source == DocumentTypeConst.SOURCE_TT05
                          select new { f.Code, f.Label, f.Searchable, f.SortOrder, TypeCode = t.Code }).ToList();
            var firstTypeCode = _khoDbContext.DocumentTypes.OrderBy(t => t.SortOrder).Select(t => t.Code).FirstOrDefault();
            var firstTypeFields = fields.Where(f => f.TypeCode == firstTypeCode).ToDictionary(f => f.Code);
            return schemaFields
                .OrderBy(s => firstTypeFields.TryGetValue(s.ElementName, out var f) ? f.SortOrder : int.MaxValue)
                .Select(s => new ViewCommonFieldDto
                {
                    Code = s.ElementName,
                    Label = firstTypeFields.TryGetValue(s.ElementName, out var f) ? f.Label : s.DisplayName,
                    DataType = s.DataType,
                    CodeGroup = s.CodeGroup,
                    Searchable = fields.Any(x => x.Code == s.ElementName && x.Searchable),
                })
                .ToList();
        }

        // Lưu cả bảng trường của một loại một lần: tên hiển thị, thứ tự, 3 cờ
        public void UpdateFields(int id, List<UpdateDocumentFieldDto> dtos)
        {
            _logger.LogInformation($"{nameof(UpdateFields)} id={id} dtos={JsonSerializer.Serialize(dtos)}");
            var documentType = _khoDbContext.DocumentTypes.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorDocumentTypeNotFound);
            var fields = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == id).ToList();
            var oldData = fields.Select(f => new { f.Id, f.Code, f.Label, f.AllowEdit, f.ShowOnTable, f.Searchable, f.SortOrder }).ToList();
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            foreach (var dto in dtos)
            {
                var field = fields.FirstOrDefault(f => f.Id == dto.Id)
                    ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldNotFound);
                var label = dto.Label.Trim();
                if (label.Length == 0 || label.Length > DocumentTypeConst.FIELD_LABEL_MAX_LENGTH)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(DocumentTypeConst.FIELD_LABEL_INVALID_FORMAT, field.Code, DocumentTypeConst.FIELD_LABEL_MAX_LENGTH));
                }
                if (dto.AllowEdit && DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS.Contains(field.Code))
                {
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldAllowEditLocked);
                }
                field.Label = label;
                field.AllowEdit = dto.AllowEdit;
                field.ShowOnTable = dto.ShowOnTable;
                field.Searchable = dto.Searchable;
                field.SortOrder = dto.SortOrder;
                field.ModifiedBy = currentUserId;
                field.ModifiedDate = now;
            }
            AddAuditLog(AuditLogConstants.ACTION_DOCUMENT_TYPE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DocumentTypeConst.AUDIT_UPDATE_FIELDS_FORMAT, documentType.Code, documentType.Name),
                oldData, fields.Select(f => new { f.Id, f.Code, f.Label, f.AllowEdit, f.ShowOnTable, f.Searchable, f.SortOrder }).ToList());
            _khoDbContext.SaveChanges();
        }

        // Thêm trường nội bộ vào cuối danh sách trường của loại
        public void CreateInternalField(int id, CreateInternalFieldDto dto)
        {
            _logger.LogInformation($"{nameof(CreateInternalField)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var documentType = _khoDbContext.DocumentTypes.FirstOrDefault(t => t.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorDocumentTypeNotFound);
            var fields = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == id).ToList();
            var code = dto.Code.Trim();
            var label = dto.Label.Trim();
            ValidateInternalField(code, label, dto.DataType, dto.MaxLength);
            // So không phân biệt hoa thường như collation của DB, để trùng mã báo đúng lỗi thay vì vướng unique index
            if (fields.Any(f => string.Equals(f.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldCodeExists);
            }
            var field = new DocumentField
            {
                DocumentTypeId = id,
                Code = code,
                Label = label,
                Source = DocumentTypeConst.SOURCE_INTERNAL,
                DataType = dto.DataType,
                MaxLength = dto.DataType == PackageSchemaFieldConst.DATA_TYPE_TEXT ? dto.MaxLength : null,
                AllowEdit = dto.AllowEdit,
                ShowOnTable = dto.ShowOnTable,
                Searchable = dto.Searchable,
                SortOrder = fields.Count == 0 ? 1 : fields.Max(f => f.SortOrder) + 1,
            };
            _khoDbContext.DocumentFields.Add(field);
            AddAuditLog(AuditLogConstants.ACTION_DOCUMENT_TYPE_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(DocumentTypeConst.AUDIT_CREATE_INTERNAL_FORMAT, field.Code, documentType.Code, documentType.Name),
                null, new { field.Code, field.Label, field.DataType, field.MaxLength, field.AllowEdit, field.ShowOnTable, field.Searchable });
            _khoDbContext.SaveChanges();
        }

        // Sửa trường nội bộ; mã và kiểu chỉ đổi được khi trường chưa có dữ liệu
        public void UpdateInternalField(int fieldId, UpdateInternalFieldDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateInternalField)} fieldId={fieldId} dto={JsonSerializer.Serialize(dto)}");
            var field = _khoDbContext.DocumentFields.FirstOrDefault(f => f.Id == fieldId)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldNotFound);
            if (field.Source != DocumentTypeConst.SOURCE_INTERNAL)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldNotInternal);
            }
            var code = dto.Code.Trim();
            var label = dto.Label.Trim();
            ValidateInternalField(code, label, dto.DataType, dto.MaxLength);
            // Collation của DB không phân biệt hoa thường nên so trong câu truy vấn là đủ
            if (_khoDbContext.DocumentFields.Any(f => f.DocumentTypeId == field.DocumentTypeId && f.Id != fieldId && f.Code == code))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldCodeExists);
            }
            if ((field.Code != code || field.DataType != dto.DataType) && FieldHasData(field.Id))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldHasData);
            }
            var oldData = new { field.Code, field.Label, field.DataType, field.MaxLength, field.AllowEdit, field.ShowOnTable, field.Searchable };
            field.Code = code;
            field.Label = label;
            field.DataType = dto.DataType;
            field.MaxLength = dto.DataType == PackageSchemaFieldConst.DATA_TYPE_TEXT ? dto.MaxLength : null;
            field.AllowEdit = dto.AllowEdit;
            field.ShowOnTable = dto.ShowOnTable;
            field.Searchable = dto.Searchable;
            field.ModifiedBy = getCurrentUserId();
            field.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_DOCUMENT_TYPE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DocumentTypeConst.AUDIT_UPDATE_INTERNAL_FORMAT, field.Code, FindDocumentTypeCode(field.DocumentTypeId)),
                oldData, new { field.Code, field.Label, field.DataType, field.MaxLength, field.AllowEdit, field.ShowOnTable, field.Searchable });
            _khoDbContext.SaveChanges();
        }

        // Xoá mềm trường nội bộ chưa có dữ liệu
        public void DeleteInternalField(int fieldId)
        {
            _logger.LogInformation($"{nameof(DeleteInternalField)} fieldId={fieldId}");
            var field = _khoDbContext.DocumentFields.FirstOrDefault(f => f.Id == fieldId)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldNotFound);
            if (field.Source != DocumentTypeConst.SOURCE_INTERNAL)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldNotInternal);
            }
            if (FieldHasData(field.Id))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldHasData);
            }
            field.Deleted = true;
            AddAuditLog(AuditLogConstants.ACTION_DOCUMENT_TYPE_UPDATE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(DocumentTypeConst.AUDIT_DELETE_INTERNAL_FORMAT, field.Code, FindDocumentTypeCode(field.DocumentTypeId)),
                new { field.Code, field.Label, field.DataType, field.MaxLength }, null);
            _khoDbContext.SaveChanges();
        }

        // Chép tên hiển thị, thứ tự, 3 cờ của trường TT05 và thêm trường nội bộ loại nguồn có mà loại đích chưa có; không xoá trường nội bộ của loại đích
        public void CopyFrom(int targetId, int sourceId)
        {
            _logger.LogInformation($"{nameof(CopyFrom)} targetId={targetId} sourceId={sourceId}");
            if (targetId == sourceId)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorCopyFromSelf);
            }
            var documentTypes = _khoDbContext.DocumentTypes.Where(t => t.Id == targetId || t.Id == sourceId).ToList();
            var target = documentTypes.FirstOrDefault(t => t.Id == targetId)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorDocumentTypeNotFound);
            var source = documentTypes.FirstOrDefault(t => t.Id == sourceId)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorDocumentTypeNotFound);
            var sourceFields = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == sourceId).OrderBy(f => f.SortOrder).ToList();
            var targetFields = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == targetId).ToList();
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();

            var copiedCount = 0;
            foreach (var field in targetFields.Where(f => f.Source == DocumentTypeConst.SOURCE_TT05))
            {
                var sourceField = sourceFields.FirstOrDefault(f => f.Source == DocumentTypeConst.SOURCE_TT05 && f.Code == field.Code);
                if (sourceField == null)
                {
                    continue;
                }
                field.Label = sourceField.Label;
                field.SortOrder = sourceField.SortOrder;
                field.AllowEdit = sourceField.AllowEdit && !DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS.Contains(field.Code);
                field.ShowOnTable = sourceField.ShowOnTable;
                field.Searchable = sourceField.Searchable;
                field.ModifiedBy = currentUserId;
                field.ModifiedDate = now;
                copiedCount++;
            }

            // Trường nội bộ mới đứng sau mọi trường hiện có của loại đích, giữ thứ tự như ở loại nguồn
            var nextSortOrder = targetFields.Count == 0 ? 1 : targetFields.Max(f => f.SortOrder) + 1;
            var newFields = sourceFields
                .Where(f => f.Source == DocumentTypeConst.SOURCE_INTERNAL
                    && !targetFields.Any(t => string.Equals(t.Code, f.Code, StringComparison.OrdinalIgnoreCase)))
                .Select(f => new DocumentField
                {
                    DocumentTypeId = targetId,
                    Code = f.Code,
                    Label = f.Label,
                    Source = DocumentTypeConst.SOURCE_INTERNAL,
                    DataType = f.DataType,
                    MaxLength = f.MaxLength,
                    AllowEdit = f.AllowEdit,
                    ShowOnTable = f.ShowOnTable,
                    Searchable = f.Searchable,
                    SortOrder = nextSortOrder++,
                })
                .ToList();
            _khoDbContext.DocumentFields.AddRange(newFields);
            AddAuditLog(AuditLogConstants.ACTION_DOCUMENT_TYPE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DocumentTypeConst.AUDIT_COPY_FORMAT, source.Code, source.Name, target.Code, target.Name, copiedCount, newFields.Count),
                null, new { SourceId = sourceId, TargetId = targetId, AddedInternalFields = newFields.Select(f => f.Code).ToList() });
            _khoDbContext.SaveChanges();
        }

        // 21 trường văn bản của lược đồ SIP_hoso: nguồn kiểu, độ dài, nhóm mã, bắt buộc của trường TT05
        private List<PackageSchemaField> FindSchemaTextFields()
        {
            return (from f in _khoDbContext.PackageSchemaFields
                    join s in _khoDbContext.PackageSchemas on f.PackageSchemaId equals s.Id
                    where s.PackageType == PackageConst.SIP_HOSO && s.MetadataType == PackageSchemaConst.METADATA_TEXT
                    orderby f.SortOrder
                    select f).ToList();
        }

        // Mã camelCase không dấu, tên hiển thị bắt buộc, kiểu Chuỗi / Số / Ngày, Chuỗi phải có độ dài tối đa
        private void ValidateInternalField(string code, string label, int dataType, int? maxLength)
        {
            if (!FieldCodeRegex.IsMatch(code))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldCodeInvalid);
            }
            if (label.Length == 0 || label.Length > DocumentTypeConst.FIELD_LABEL_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(DocumentTypeConst.LABEL_INVALID_FORMAT, DocumentTypeConst.FIELD_LABEL_MAX_LENGTH));
            }
            if (!DocumentTypeConst.INTERNAL_DATA_TYPES.Contains(dataType))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldDataTypeInvalid);
            }
            if (dataType == PackageSchemaFieldConst.DATA_TYPE_TEXT && (maxLength is null or < 1 || maxLength > DocumentTypeConst.FIELD_TEXT_MAX_LENGTH))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFieldMaxLengthRequired);
            }
        }

        // Mã loại văn bản cho nội dung nhật ký của thao tác trên trường
        private string FindDocumentTypeCode(int documentTypeId)
        {
            return _khoDbContext.DocumentTypes.Where(t => t.Id == documentTypeId).Select(t => t.Code).First();
        }

        // Trường đã có giá trị ở văn bản lưu trữ (mọi trạng thái hồ sơ) thì không đổi mã / kiểu và không xoá
        private bool FieldHasData(int fieldId)
        {
            return _khoDbContext.ArchiveDocumentDatas.Any(v => v.FieldId == fieldId);
        }
    }
}
