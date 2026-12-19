using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.Topic;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/topic")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class TopicController : BaseController
    {
        private readonly ITopicService _topicService;

        public TopicController(ILogger<TopicController> logger, ITopicService topicService) : base(logger)
        {
            _topicService = topicService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_TOPIC_VIEW)]
        public ApiResponse FindAll([FromQuery] FindTopicDto dto)
        {
            try
            {
                return new(_topicService.FindAll(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_topicService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_TOPIC_UPDATE)]
        public ApiResponse Create([FromBody] CreateTopicDto dto)
        {
            try
            {
                return new(_topicService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_UPDATE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateTopicDto dto)
        {
            try
            {
                _topicService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_UPDATE)]
        public ApiResponse Delete([FromRoute] int id)
        {
            try
            {
                _topicService.Delete(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/dossiers")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_VIEW)]
        public ApiResponse FindDossiers([FromRoute] int id, [FromQuery] FindPagingTopicDossierDto dto)
        {
            try
            {
                return new(_topicService.FindDossiers(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/dossiers")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_UPDATE)]
        public ApiResponse AddDossiers([FromRoute] int id, [FromBody] AddTopicDossiersDto dto)
        {
            try
            {
                _topicService.AddDossiers(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id:int}/dossiers/{dossierId:int}")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_UPDATE)]
        public ApiResponse RemoveDossier([FromRoute] int id, [FromRoute] int dossierId)
        {
            try
            {
                _topicService.RemoveDossier(id, dossierId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("dossier/{dossierId:int}")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_VIEW)]
        public ApiResponse FindTopicsOfDossier([FromRoute] int dossierId)
        {
            try
            {
                return new(_topicService.FindTopicsOfDossier(dossierId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("dossier/{dossierId:int}")]
        [Permission(PermissionConstants.FUNCTION_TOPIC_UPDATE)]
        public ApiResponse SetTopicsOfDossier([FromRoute] int dossierId, [FromBody] SetDossierTopicsDto dto)
        {
            try
            {
                _topicService.SetTopicsOfDossier(dossierId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Trưng bày do người duyệt công bố bật (Luật Lưu trữ 2024 Đ43), không cần quyền sửa chuyên đề
        [HttpPut("{id:int}/public")]
        [Permission(PermissionConstants.FUNCTION_PUBLISH_APPROVE)]
        public ApiResponse UpdatePublic([FromRoute] int id, [FromBody] UpdateTopicPublicDto dto)
        {
            try
            {
                _topicService.UpdatePublic(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
