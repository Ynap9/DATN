using System.Text.Json;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;

namespace sh.be.domain.Module.Core.Services
{
    public static class BackgroundTaskDomainService
    {
        // Phần tham số import cần cho tên tác vụ
        private record ImportTitleParameters(string? Source, string? Mode);
        private record AiOcrTitleParameters(string? EditedMode);
        private record PackageTitleParameters(int? SessionId);

        // Tên tác vụ cho người đọc dựng từ Kind và tham số (import thêm nguồn + kiểu); Kind lạ hoặc tham số hỏng thì trả nguyên Kind
        public static string BuildTitle(string kind, string? parametersJson)
        {
            if (kind == BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL)
            {
                return BackgroundTaskConst.TITLE_EXPORT_EXCEL;
            }
            if (kind == BackgroundTaskConst.KIND_SUBMISSION_EXPORT_SHEET)
            {
                return BackgroundTaskConst.TITLE_EXPORT_SHEET;
            }
            if (kind == BackgroundTaskConst.KIND_PROJECT_STORAGE_RELEASE)
            {
                return BackgroundTaskConst.TITLE_PROJECT_STORAGE_RELEASE;
            }
            if (kind == BackgroundTaskConst.KIND_DEV_DELAY)
            {
                return BackgroundTaskConst.TITLE_DEV_DELAY;
            }
            if (kind == BackgroundTaskConst.KIND_AI_OCR_PROJECT)
            {
                string? editedMode;
                try
                {
                    editedMode = String.IsNullOrEmpty(parametersJson) ? null : JsonSerializer.Deserialize<AiOcrTitleParameters>(parametersJson)?.EditedMode;
                }
                catch (JsonException)
                {
                    return kind;
                }
                return editedMode switch
                {
                    AiOcrConst.EDITED_MODE_OVERWRITE => String.Format(BackgroundTaskConst.TITLE_AI_OCR_PROJECT_FORMAT, BackgroundTaskConst.TITLE_AI_OCR_MODE_OVERWRITE),
                    AiOcrConst.EDITED_MODE_SKIP => String.Format(BackgroundTaskConst.TITLE_AI_OCR_PROJECT_FORMAT, BackgroundTaskConst.TITLE_AI_OCR_MODE_SKIP),
                    _ => kind,
                };
            }
            if (kind is BackgroundTaskConst.KIND_PACKAGE_VERIFY or BackgroundTaskConst.KIND_PACKAGE_BUILD)
            {
                int? sessionId;
                try
                {
                    sessionId = String.IsNullOrEmpty(parametersJson) ? null : JsonSerializer.Deserialize<PackageTitleParameters>(parametersJson)?.SessionId;
                }
                catch (JsonException)
                {
                    return kind;
                }
                if (sessionId == null)
                {
                    return kind;
                }
                return String.Format(kind == BackgroundTaskConst.KIND_PACKAGE_VERIFY ? BackgroundTaskConst.TITLE_PACKAGE_VERIFY_FORMAT
                    : BackgroundTaskConst.TITLE_PACKAGE_BUILD_FORMAT, sessionId);
            }
            if (kind != BackgroundTaskConst.KIND_SUBMISSION_IMPORT || String.IsNullOrEmpty(parametersJson))
            {
                return kind;
            }

            ImportTitleParameters? parameters;
            try
            {
                parameters = JsonSerializer.Deserialize<ImportTitleParameters>(parametersJson);
            }
            catch (JsonException)
            {
                return kind;
            }
            var sourceLabel = parameters?.Source switch
            {
                SubmissionConst.IMPORT_SOURCE_GOOGLE => BackgroundTaskConst.TITLE_IMPORT_SOURCE_GOOGLE,
                SubmissionConst.IMPORT_SOURCE_EXCEL => BackgroundTaskConst.TITLE_IMPORT_SOURCE_EXCEL,
                _ => null,
            };
            var modeLabel = parameters?.Mode switch
            {
                SubmissionConst.IMPORT_MODE_APPEND => BackgroundTaskConst.TITLE_IMPORT_MODE_APPEND,
                SubmissionConst.IMPORT_MODE_BLANK => BackgroundTaskConst.TITLE_IMPORT_MODE_BLANK,
                SubmissionConst.IMPORT_MODE_OVERWRITE => BackgroundTaskConst.TITLE_IMPORT_MODE_OVERWRITE,
                _ => null,
            };
            return sourceLabel != null && modeLabel != null ? String.Format(BackgroundTaskConst.TITLE_IMPORT_FORMAT, sourceLabel, modeLabel) : kind;
        }
    }
}
