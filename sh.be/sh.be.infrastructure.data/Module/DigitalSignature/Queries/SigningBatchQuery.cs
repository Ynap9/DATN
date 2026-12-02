using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using sh.be.applications.Module.DigitalSignature.Interfaces.Queries;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.infrastructure.data.Module.DigitalSignature.Queries
{
    public class SigningBatchQuery : BaseQuery, ISigningBatchQuery
    {
        public SigningBatchQuery(ShDbContext shDbContext, IMapper mapper) : base(shDbContext, mapper)
        {
        }

        public Task<FindSigningBatchByIdDto?> FindById(int id)
        {
            return _shDbContext.SigningBatches
                .AsNoTracking()
                .Where(sb => sb.Id == id)
                .ProjectTo<FindSigningBatchByIdDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
        }

        public Task<FindSigningBatchByIdDto?> FindRunning(string createdBy)
        {
            return _shDbContext.SigningBatches
                .AsNoTracking()
                .Where(sb => sb.CreatedBy == createdBy && SigningBatchConst.RUNNING_STATUSES.Contains(sb.Status))
                .OrderByDescending(sb => sb.Id)
                .ProjectTo<FindSigningBatchByIdDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
        }

        // ownerUserId null = Admin xem mọi lô; có giá trị = chỉ lô do người đó tạo
        public async Task<BaseResponsePagingDto<GetListSigningBatchDto>> FindPaging(FindPagingSigningBatchDto dto, string? ownerUserId)
        {
            var query = _shDbContext.SigningBatches.AsNoTracking().AsQueryable();
            if (ownerUserId != null)
            {
                query = query.Where(sb => sb.CreatedBy == ownerUserId);
            }
            else if (!string.IsNullOrEmpty(dto.CreatedBy))
            {
                query = query.Where(sb => sb.CreatedBy == dto.CreatedBy);
            }
            if (!string.IsNullOrEmpty(dto.Keyword))
            {
                query = query.Where(sb => sb.SignedFolderName!.Contains(dto.Keyword));
            }
            if (dto.Status.HasValue)
            {
                query = query.Where(sb => sb.Status == dto.Status.Value);
            }
            if (dto.FromDate.HasValue)
            {
                var fromDate = dto.FromDate.Value.Date;
                query = query.Where(sb => sb.CreatedDate >= fromDate);
            }
            if (dto.ToDate.HasValue)
            {
                var toDateExclusive = dto.ToDate.Value.Date.AddDays(1);
                query = query.Where(sb => sb.CreatedDate < toDateExclusive);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(sb => sb.CreatedDate)
                .ThenByDescending(sb => sb.Id)
                .Paging(dto)
                .Select(sb => new GetListSigningBatchDto
                {
                    Id = sb.Id,
                    SignedFolderName = sb.SignedFolderName,
                    TemplateId = sb.TemplateId,
                    TemplateName = _shDbContext.Templates.Where(t => t.Id == sb.TemplateId).Select(t => t.Name).FirstOrDefault(),
                    ProjectName = sb.ProjectName,
                    CertificateSubject = sb.CertificateSubject,
                    Status = sb.Status,
                    TotalFiles = sb.TotalFiles,
                    SignedFiles = sb.SignedFiles,
                    FailedFiles = sb.FailedFiles,
                    StartedAt = sb.StartedAt,
                    FinishedAt = sb.FinishedAt,
                    CreatedDate = sb.CreatedDate,
                    CreatedByName = _shDbContext.Users.Where(u => u.Id == sb.CreatedBy).Select(u => u.FullName != "" ? u.FullName : u.UserName).FirstOrDefault(),
                })
                .ToListAsync();

            return new BaseResponsePagingDto<GetListSigningBatchDto> { Items = items, TotalItems = totalCount };
        }

        public Task<List<GetListSigningBatchFileDto>> GetFiles(int signingBatchId)
        {
            return _shDbContext.SigningBatchFiles
                .AsNoTracking()
                .Where(sbf => sbf.SigningBatchId == signingBatchId)
                .OrderBy(sbf => sbf.Order)
                .ProjectTo<GetListSigningBatchFileDto>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }
    }
}
