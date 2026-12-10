using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Construction.Dtos.QaAssignment;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Repositories;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Construction.Implements
{
    public class QaAssignmentService : BaseService, IQaAssignmentService
    {
        private readonly IQaSamplingConfigRepository _qaSamplingConfigRepository;
        private readonly IQaTicketRepository _qaTicketRepository;
        private readonly ISubmissionAssignmentService _submissionAssignmentService;
        private readonly IProjectRepository _projectRepository;
        private readonly IQaAssignmentQuery _qaAssignmentQuery;
        private readonly QaAssignmentDomainService _qaAssignmentDomainService;
        private readonly SubmissionDomainService _submissionDomainService;

        public QaAssignmentService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<QaAssignmentService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IQaSamplingConfigRepository qaSamplingConfigRepository, IQaTicketRepository qaTicketRepository, IProjectRepository projectRepository,
            IQaAssignmentQuery qaAssignmentQuery, QaAssignmentDomainService qaAssignmentDomainService,
            SubmissionDomainService submissionDomainService, ISubmissionAssignmentService submissionAssignmentService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _qaSamplingConfigRepository = qaSamplingConfigRepository;
            _qaTicketRepository = qaTicketRepository;
            _submissionAssignmentService = submissionAssignmentService;
            _projectRepository = projectRepository;
            _qaAssignmentQuery = qaAssignmentQuery;
            _qaAssignmentDomainService = qaAssignmentDomainService;
            _submissionDomainService = submissionDomainService;
        }

        public async Task<ViewQaSamplingConfigDto> FindConfig(int projectId)
        {
            _logger.LogInformation($"{nameof(FindConfig)}, projectId={projectId}");
            _ = await _projectRepository.FindByIdAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var config = await _qaAssignmentDomainService.GetConfigOrDefaultAsync(projectId);
            return _mapper.Map<ViewQaSamplingConfigDto>(config);
        }

        // Bật / tắt chấm mẫu, đặt phần trăm mẫu và ngưỡng sai của dự án; dự án không QA → 345.
        // Bật chỉ khi chưa có văn bản nào vào QA chấm toàn bộ (360), tắt chỉ khi hết phiếu chấm mẫu chưa xong (357)
        public async Task UpdateConfig(UpdateQaSamplingConfigDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateConfig)}, dto={JsonSerializer.Serialize(dto)}");
            var project = await _projectRepository.FindByIdAsync(dto.ProjectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureQaEnabled();

            var now = GetVietnamTime();
            var config = await _qaSamplingConfigRepository.FindByProjectAsync(dto.ProjectId);
            var wasEnabled = config?.IsEnabled ?? false;
            var oldData = config == null ? null : ToAuditData(config);
            if (config == null)
            {
                config = QaSamplingConfig.Create(dto.ProjectId, dto.IsEnabled, dto.SamplePercent, dto.ThresholdPercent, getCurrentUserId(), now);
            }
            else
            {
                config.Update(dto.IsEnabled, dto.SamplePercent, dto.ThresholdPercent, getCurrentUserId(), now);
            }

            if (!wasEnabled && config.IsEnabled)
            {
                QaAssignmentDomainService.EnsureCanEnable(await _qaTicketRepository.AnyQaActivityAsync(dto.ProjectId)
                    || await _submissionAssignmentService.HasActiveQaOwnershipAsync(dto.ProjectId));
            }
            else if (wasEnabled && !config.IsEnabled)
            {
                QaAssignmentDomainService.EnsureCanDisable(await _qaTicketRepository.AnyOpenSampleTicketAsync(dto.ProjectId));
            }

            if (oldData == null)
            {
                _qaSamplingConfigRepository.Add(config);
            }
            else
            {
                _qaSamplingConfigRepository.Update(config);
            }
            AddAuditLog(AuditLogConstants.ACTION_QA_SAMPLING_CONFIG_UPDATE, oldData == null ? AuditLogConstants.ACTION_TYPE_CREATE : AuditLogConstants.ACTION_TYPE_UPDATE,
                $"Cấu hình chấm mẫu dự án {project.Name}: {(config.IsEnabled ? "bật" : "tắt")}, mẫu {config.SamplePercent}%, ngưỡng {config.ThresholdPercent}%", oldData, ToAuditData(config));
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<BaseResponsePagingDto<GetListQaTicketDto>> FindTicketPaging(FindPagingQaTicketDto dto)
        {
            _logger.LogInformation($"{nameof(FindTicketPaging)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > SubmissionConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {SubmissionConst.MAX_PAGE_SIZE}");
            }
            var currentUserId = getCurrentUserId();
            var access = await _qaAssignmentDomainService.GetAccessAsync(currentUserId);
            return await _qaAssignmentQuery.FindTicketPaging(dto, access.IsAdmin ? null : currentUserId);
        }

        public async Task<FindQaTicketByIdDto> FindTicketById(int id)
        {
            _logger.LogInformation($"{nameof(FindTicketById)}, id={id}");
            await _qaAssignmentDomainService.EnsureVisibleTicketAsync(id, getCurrentUserId());
            return await _qaAssignmentQuery.FindTicketById(id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketNotFound);
        }

        // Huỷ phiếu QA, trả văn bản chưa QA đạt về chưa giao; dự án không QA → 345
        public async Task<FindQaTicketByIdDto> CancelTicket(int id)
        {
            _logger.LogInformation($"{nameof(CancelTicket)}, id={id}");
            var currentUserId = getCurrentUserId();
            var access = await _qaAssignmentDomainService.GetAccessAsync(currentUserId);
            var ticket = await _qaAssignmentDomainService.EnsureVisibleTicketAsync(id, currentUserId, access);
            var project = await _submissionDomainService.EnsureEditableProjectAsync(ticket.ProjectId, access.IsAdmin);
            project.EnsureQaEnabled();
            var oldStatus = ticket.Status;

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var releasedCount = await _qaAssignmentDomainService.CancelTicketAsync(ticket, currentUserId, GetVietnamTime());
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Huỷ phiếu #{ticket.Id} (dự án {project.Name}), trả {releasedCount} văn bản chưa QA Đạt về chưa giao",
                    new { ticket.Id, Status = oldStatus }, new { ticket.Id, ticket.Status, ReleasedCount = releasedCount });
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(CancelTicket)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            return await _qaAssignmentQuery.FindTicketById(ticket.Id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketNotFound);
        }

        private static object ToAuditData(QaSamplingConfig config)
        {
            return new
            {
                config.ProjectId,
                config.IsEnabled,
                config.SamplePercent,
                config.ThresholdPercent,
            };
        }
    }
}
