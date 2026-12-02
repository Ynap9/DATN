using sh.be.applications.Base.Dtos.DataReader;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Construction.Interfaces.Services
{
    public interface ISubmissionService
    {
        Task<ViewVerifyImportAppendSubmissionDto> VerifyImportAppend(ImportSheetSubmissionDto dto);
        Task<ViewImportSubmissionResultDto> ImportAppend(ImportSheetSubmissionDto dto);
        Task<ViewVerifyImportBlankSubmissionDto> VerifyImportBlank(ImportSheetSubmissionDto dto);
        Task<ViewImportSubmissionResultDto> ImportBlank(ImportSheetSubmissionDto dto);
        Task<ViewVerifyImportOverwriteSubmissionDto> VerifyImportOverwrite(ImportOverwriteSubmissionDto dto);
        Task<ViewImportSubmissionResultDto> ImportOverwrite(ImportOverwriteSubmissionDto dto);
        Task<List<SheetHeaderDto>> GetImportSheetHeaders(GetImportSheetHeadersDto dto);
        Task<List<ViewImportFieldMappingDto>> MatchImportFieldMapping(MatchImportFieldMappingDto dto);
        Task<List<ViewImportFieldMappingDto>> SaveImportFieldMapping(SaveImportFieldMappingDto dto);
        Task<UploadImportExcelResultDto> UploadImportExcel(UploadImportExcelDto dto);
        Task<ViewVerifyImportAppendSubmissionDto> VerifyImportExcelAppend(ImportExcelSubmissionDto dto);
        Task<ViewVerifyImportBlankSubmissionDto> VerifyImportExcelBlank(ImportExcelSubmissionDto dto);
        Task<ViewVerifyImportOverwriteSubmissionDto> VerifyImportExcelOverwrite(ImportExcelOverwriteSubmissionDto dto);
        Task<ViewSubmissionImportJobDto> CreateImportExcelAppendJob(ImportExcelSubmissionDto dto);
        Task<ViewSubmissionImportJobDto> CreateImportExcelBlankJob(ImportExcelSubmissionDto dto);
        Task<ViewSubmissionImportJobDto> CreateImportExcelOverwriteJob(ImportExcelOverwriteSubmissionDto dto);
        Task<ViewSubmissionImportJobDto> FindImportJob(string jobId);
        Task<string> ImportExcelAppendFromJob(ImportExcelSubmissionDto dto, string userId);
        Task<string> ImportExcelBlankFromJob(ImportExcelSubmissionDto dto, string userId);
        Task<string> ImportExcelOverwriteFromJob(ImportExcelOverwriteSubmissionDto dto, string userId);
        Task<BaseResponsePagingDto<GetListSubmissionDto>> FindPaging(FindPagingSubmissionDto dto);
        Task<ViewSubmissionDetailDto> FindById(int id, FindSubmissionDetailDto dto);
        Task<string> GetSignedFileUrl(int id);
        Task<ViewSubmissionDetailDto> FindNext(int id, SubmissionFilterDto dto);
        Task<ViewSubmissionDetailDto> FindPrevious(int id, SubmissionFilterDto dto);
        Task<ViewCountSubmissionDto> Count(SubmissionFilterDto dto);
        Task<ViewLatestWorkingSubmissionDto?> FindLatestWorking(FindLatestWorkingSubmissionDto dto);
        Task<ViewCheckSubmissionResultDto> Check(CheckSubmissionDto dto);
        Task<BaseResponsePagingDto<GetListSubmissionLogDto>> FindLogPaging(int id, FindPagingSubmissionLogDto dto);
        Task<BaseResponsePagingDto<GetListQaSubmissionDto>> FindQaPaging(FindPagingQaSubmissionDto dto);
        Task<ViewQaSubmissionDetailDto> FindQaById(int id, FindQaSubmissionDetailDto dto);
        Task<ViewQaResultDto> ReviewQa(ReviewQaSubmissionDto dto);
        Task<BaseResponsePagingDto<GetListSubmissionQaLogDto>> FindQaLogPaging(int id, FindPagingSubmissionQaLogDto dto);
        Task<List<GetListSubmissionFieldValueDto>> FindFieldValues(FindSubmissionFieldValueDto dto);
        Task<ViewSubmissionTreeDto> FindTree(FindSubmissionTreeDto dto);
        Task<BaseResponsePagingDto<GetListProjectSubmissionLogDto>> FindProjectLogPaging(FindPagingProjectSubmissionLogDto dto);
        Task<ViewSubmissionSummaryDto> FindSummary(FindSubmissionSummaryDto dto);
        Task<ViewProgressDailyStatsDto> FindProgressDailyStats(FindProgressStatsDto dto);
        Task<ViewProgressUserStatsDto> FindProgressUserStats(FindProgressStatsDto dto);
        Task<ViewQaStatsSummaryDto> FindQaStatsSummary(FindQaStatsDto dto);
        Task<List<GetListQaFieldStatsDto>> FindQaFieldStats(FindQaStatsDto dto);
        Task<BaseResponsePagingDto<GetListQaEntryUserStatsDto>> FindQaEntryUserStatsPaging(FindPagingQaEntryUserStatsDto dto);
        Task<List<GetListSubmissionTimelineDto>> FindTimeline(int id);
        Task<ViewDeleteSubmissionResultDto> Delete(DeleteSubmissionDto dto);
        Task<ExportFileDto> ExportExcel(ExportSubmissionDto dto);
        Task<ExportFileDto> ExportExcelFromJob(ExportSubmissionDto dto);
        Task<ViewSubmissionExportJobDto> CreateExportJob(ExportSubmissionDto dto);
        Task<ViewSubmissionExportJobDto> FindExportJob(string jobId);
        Task<List<string>> GetExportSheetNames(GetExportSheetNamesDto dto);
        Task<ViewSubmissionExportSheetJobDto> CreateExportSheetJob(ExportSheetSubmissionDto dto);
        Task<ViewSubmissionExportSheetJobDto> FindExportSheetJob(string jobId);
        Task ExportSheetFromJob(ExportSheetSubmissionDto dto);
    }
}
