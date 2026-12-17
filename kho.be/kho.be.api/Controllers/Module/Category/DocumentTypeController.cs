using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Category.Dtos.DocumentType;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Category
{
    [Route("api/v{version:apiVersion}/category/document-type")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DocumentTypeController : BaseController
    {
        private readonly IDocumentTypeService _documentTypeService;

        public DocumentTypeController(ILogger<DocumentTypeController> logger, IDocumentTypeService documentTypeService) : base(logger)
        {
            _documentTypeService = documentTypeService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingDocumentTypeDto dto)
        {
            try
            {
                return new(_documentTypeService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("common-fields")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW)]
        public ApiResponse FindCommonFields()
        {
            try
            {
                return new(_documentTypeService.FindCommonFields());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_documentTypeService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/fields")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE)]
        public ApiResponse UpdateFields([FromRoute] int id, [FromBody] List<UpdateDocumentFieldDto> dtos)
        {
            try
            {
                _documentTypeService.UpdateFields(id, dtos);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/internal-fields")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE)]
        public ApiResponse CreateInternalField([FromRoute] int id, [FromBody] CreateInternalFieldDto dto)
        {
            try
            {
                _documentTypeService.CreateInternalField(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("internal-fields/{fieldId}")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE)]
        public ApiResponse UpdateInternalField([FromRoute] int fieldId, [FromBody] UpdateInternalFieldDto dto)
        {
            try
            {
                _documentTypeService.UpdateInternalField(fieldId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("internal-fields/{fieldId}")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE)]
        public ApiResponse DeleteInternalField([FromRoute] int fieldId)
        {
            try
            {
                _documentTypeService.DeleteInternalField(fieldId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/copy-from/{sourceId}")]
        [Permission(PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE)]
        public ApiResponse CopyFrom([FromRoute] int id, [FromRoute] int sourceId)
        {
            try
            {
                _documentTypeService.CopyFrom(id, sourceId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
