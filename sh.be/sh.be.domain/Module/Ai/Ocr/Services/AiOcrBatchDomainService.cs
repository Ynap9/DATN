using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Ai.Ocr.Services
{
    // Luật thuần của OCR cả dự án: văn bản đã sửa, số chỗ gọi model, ước tính token, ghép kết quả vào dữ liệu văn bản
    public static class AiOcrBatchDomainService
    {
        // Cách xử lý văn bản đã sửa; null là chưa chọn (API trả số liệu để hỏi người bấm)
        public static string? NormalizeEditedMode(string? editedMode)
        {
            var mode = editedMode?.Trim().ToUpperInvariant();
            if (String.IsNullOrEmpty(mode))
            {
                return null;
            }
            if (!AiOcrConst.EDITED_MODES.Contains(mode))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, AiOcrConst.EDITED_MODE_INVALID);
            }
            return mode;
        }

        // Văn bản đã sửa: đã kiểm hoặc bị trả lại, đang có người nhập giữ phiếu, hoặc có dữ liệu ở trường OCR
        public static bool IsEdited(int statusCheck, bool hasDataHolder, List<SubmissionData> datas, HashSet<int> ocrFieldIds)
        {
            return statusCheck != SubmissionConst.NOT_CHECKED
                || hasDataHolder
                || datas.Any(data => ocrFieldIds.Contains(data.DocumentFieldId) && SubmissionImportDomainService.NormalizeImportValue(data.Data).Length > 0);
        }

        // Số trường sh.ai đọc song song trong một văn bản: không vượt số luồng nhà cung cấp cho phép
        public static int ResolveFieldConcurrency(int serviceFieldConcurrency, int providerMaxConcurrency)
        {
            return Math.Max(1, Math.Min(serviceFieldConcurrency, providerMaxConcurrency));
        }

        // Số lời gọi model một văn bản có thể chạy cùng lúc = số chỗ giữ ở nhà cung cấp
        public static int ResolveSlotCount(int fieldCount, int fieldConcurrency)
        {
            return Math.Max(1, Math.Min(fieldCount, fieldConcurrency));
        }

        // Token giữ chỗ cho một văn bản: trung bình các lượt đọc thành công của cặp, chưa có thì ước theo số trường
        public static long EstimateTokens(long? averageTokens, int fieldCount)
        {
            return averageTokens is > 0 ? averageTokens.Value : (long)Math.Max(1, fieldCount) * AiOcrConst.ESTIMATED_TOKENS_PER_CALL;
        }

        // Ghép giá trị model đọc được vào dữ liệu văn bản: trường model trả rỗng hoặc dài quá độ dài cột giữ giá trị cũ (không dừng cả lượt OCR); trường chưa có dòng thì tạo mới.
        // Chỉ đổi dữ liệu, không đụng trạng thái kiểm / QA của văn bản
        public static AiOcrWritePlan BuildWritePlan(Submission submission, Dictionary<int, string> valuesByFieldId, List<SubmissionData> existingDatas,
            Dictionary<int, int> orderFieldImportByFieldId, string modifiedBy, DateTime modifiedDate)
        {
            var datasByFieldId = existingDatas
                .GroupBy(data => data.DocumentFieldId)
                .ToDictionary(group => group.Key, group => group.OrderBy(data => data.Id).First());
            var datasToInsert = new List<SubmissionData>();
            var changes = new List<SubmissionDataChange>();
            foreach (var (documentFieldId, value) in valuesByFieldId)
            {
                if (!orderFieldImportByFieldId.TryGetValue(documentFieldId, out var orderFieldImport)
                    || SubmissionImportDomainService.NormalizeImportValue(value).Length > SubmissionConst.FIELD_DATA_MAX_LENGTH)
                {
                    continue;
                }
                if (datasByFieldId.TryGetValue(documentFieldId, out var data))
                {
                    var oldData = data.Data;
                    if (data.Overwrite(value, modifiedBy, modifiedDate))
                    {
                        changes.Add(new SubmissionDataChange(documentFieldId, oldData, data.Data));
                    }
                    continue;
                }
                var newData = SubmissionImportDomainService.NormalizeImportValue(value);
                if (newData.Length == 0)
                {
                    continue;
                }
                datasToInsert.Add(submission.CreateData(documentFieldId, newData, orderFieldImport, String.Empty, modifiedBy, modifiedDate));
                changes.Add(new SubmissionDataChange(documentFieldId, String.Empty, newData));
            }
            return new AiOcrWritePlan(datasToInsert, changes);
        }
    }

    public record AiOcrWritePlan(List<SubmissionData> DatasToInsert, List<SubmissionDataChange> Changes)
    {
        // Thay giá trị đang có (không tính ô trống được điền): phải ghi nhật ký cũ → mới
        public List<SubmissionDataChange> OverwrittenChanges => Changes.Where(change => SubmissionImportDomainService.NormalizeImportValue(change.OldData).Length > 0).ToList();
    }
}
