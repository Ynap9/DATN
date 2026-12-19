using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Submission.Dtos.Registration;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Submission
{
    // Đăng ký nộp: ghi của cơ quan nộp cần Registration.Submit, xem cần Submit hoặc View (service lọc phạm vi), xét cần Review
    [Route("api/v{version:apiVersion}/submission/registration")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SubmissionRegistrationController : BaseController
    {
        private readonly ISubmissionRegistrationService _registrationService;

        public SubmissionRegistrationController(ILogger<SubmissionRegistrationController> logger, ISubmissionRegistrationService registrationService) : base(logger)
        {
            _registrationService = registrationService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW)]
        public ApiResponse FindRegistrationPaging([FromQuery] FindPagingRegistrationDto dto)
        {
            try
            {
                return new(_registrationService.FindRegistrationPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW)]
        public ApiResponse FindRegistrationById([FromRoute] int id)
        {
            try
            {
                return new(_registrationService.FindRegistrationById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse CreateRegistration([FromBody] SaveRegistrationDto dto)
        {
            try
            {
                return new(_registrationService.CreateRegistration(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse UpdateRegistration([FromBody] UpdateRegistrationDto dto)
        {
            try
            {
                _registrationService.UpdateRegistration(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public async Task<ApiResponse> DeleteRegistration([FromRoute] int id)
        {
            try
            {
                await _registrationService.DeleteRegistration(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/catalog")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse ReplaceCatalog([FromRoute] int id, [FromBody] List<SaveCatalogItemDto> items)
        {
            try
            {
                _registrationService.ReplaceCatalog(id, items);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/catalog/import")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> ImportCatalogFromExcel([FromRoute] int id, [FromForm] ImportCatalogDto dto)
        {
            try
            {
                return new(await _registrationService.ImportCatalogFromExcel(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/request-letter")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> UploadRequestLetter([FromRoute] int id, [FromForm] UploadRequestLetterDto dto)
        {
            try
            {
                await _registrationService.UploadRequestLetter(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/submit")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public async Task<ApiResponse> SubmitRegistration([FromRoute] int id)
        {
            try
            {
                return new(await _registrationService.SubmitRegistration(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("catalog-item/{id}/comment")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_REVIEW)]
        public ApiResponse CommentCatalogItem([FromRoute] int id, [FromBody] CommentCatalogItemDto dto)
        {
            try
            {
                _registrationService.CommentCatalogItem(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/return")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_REVIEW)]
        public async Task<ApiResponse> ReturnRegistration([FromRoute] int id, [FromBody] ReturnRegistrationDto dto)
        {
            try
            {
                await _registrationService.ReturnRegistration(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/agree")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_REVIEW)]
        public async Task<ApiResponse> AgreeRegistration([FromRoute] int id, [FromBody] AgreeRegistrationDto dto)
        {
            try
            {
                await _registrationService.AgreeRegistration(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/reject")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_REVIEW)]
        public async Task<ApiResponse> RejectRegistration([FromRoute] int id, [FromBody] RejectRegistrationDto dto)
        {
            try
            {
                await _registrationService.RejectRegistration(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("fonds")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse FindFondsForRegistration()
        {
            try
            {
                return new(_registrationService.FindFondsForRegistration());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/review-fonds")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_REVIEW)]
        public ApiResponse FindFondsForReview([FromRoute] int id)
        {
            try
            {
                return new(_registrationService.FindFondsForReview(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("current-agency")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse FindCurrentAgency()
        {
            try
            {
                return new(_registrationService.FindCurrentAgency());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("agencies")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_VIEW)]
        public ApiResponse FindAgencyOptions()
        {
            try
            {
                return new(_registrationService.FindAgencyOptions());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/catalog/export")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW)]
        public IActionResult ExportCatalog([FromRoute] int id)
        {
            try
            {
                var file = _registrationService.ExportCatalog(id);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpGet("{id}/handover")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindHandover([FromRoute] int id)
        {
            try
            {
                return new(_registrationService.FindHandover(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/handover")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse SaveHandover([FromRoute] int id, [FromBody] SaveHandoverDto dto)
        {
            try
            {
                _registrationService.SaveHandover(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/handover/report")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public IActionResult ExportHandoverReport([FromRoute] int id)
        {
            try
            {
                var file = _registrationService.ExportHandoverReport(id);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpGet("catalog-template/{catalogType}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public IActionResult ExportCatalogTemplate([FromRoute] int catalogType)
        {
            try
            {
                var file = _registrationService.ExportCatalogTemplate(catalogType);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
