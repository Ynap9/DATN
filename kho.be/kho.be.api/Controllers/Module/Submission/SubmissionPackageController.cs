using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Submission.Dtos.Package;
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
    // Gói nộp và tài liệu kèm theo của đăng ký: ghi cần Registration.Submit (service chỉ cho tài khoản của cơ quan nộp),
    // xem cần Submit, View hoặc Receive (service lọc phạm vi)
    [Route("api/v{version:apiVersion}/submission/package")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SubmissionPackageController : BaseController
    {
        private readonly ISubmissionPackageService _packageService;

        public SubmissionPackageController(ILogger<SubmissionPackageController> logger, ISubmissionPackageService packageService) : base(logger)
        {
            _packageService = packageService;
        }

        [HttpPost("{registrationId}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> UploadPackages([FromRoute] int registrationId, [FromForm] UploadSubmissionPackageDto dto)
        {
            try
            {
                return new(await _packageService.UploadPackages(registrationId, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{registrationId}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindPackages([FromRoute] int registrationId)
        {
            try
            {
                return new(_packageService.FindPackages(registrationId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public async Task<ApiResponse> DeletePackage([FromRoute] int id)
        {
            try
            {
                await _packageService.DeletePackage(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{registrationId}/attachments")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> UploadAttachments([FromRoute] int registrationId, [FromForm] UploadSubmissionAttachmentDto dto)
        {
            try
            {
                await _packageService.UploadAttachments(registrationId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{registrationId}/attachments")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindAttachments([FromRoute] int registrationId)
        {
            try
            {
                return new(_packageService.FindAttachments(registrationId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("attachment/{id}/url")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindAttachmentUrl([FromRoute] int id)
        {
            try
            {
                return new(_packageService.FindAttachmentUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("attachment/{id}")]
        [Permission(PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public async Task<ApiResponse> DeleteAttachment([FromRoute] int id)
        {
            try
            {
                await _packageService.DeleteAttachment(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
