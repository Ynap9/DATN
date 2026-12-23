using sh.be.domain.Module.Construction.DocumentFields.Entities;
using sh.be.domain.Module.Construction.DocumentFields.Repositories;
using sh.be.domain.Module.Construction.DocumentTypes.Repositories;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace sh.be.domain.Module.Construction.Submissions.Services
{
    public class SubmissionDomainService
    {
        private readonly ISubmissionRepository _submissionRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IDocumentTypeRepository _documentTypeRepository;
        private readonly IDocumentFieldRepository _documentFieldRepository;

        // Bảng gộp theo hồ sơ: (mẫu, nhóm năm, nhóm tháng, nhóm ngày) trên chuỗi đã bỏ dấu, chữ thường: "2024-04-26", "26/04/2024" / "5-11-2024", "17 tháng 05 năm 2024"
        private static readonly (Regex Pattern, int Year, int Month, int Day)[] DatePatterns =
        [
            (new Regex(@"(\d{4})[-/.](\d{1,2})[-/.](\d{1,2})", RegexOptions.Compiled), 1, 2, 3),
            (new Regex(@"(\d{1,2})[-/.](\d{1,2})[-/.](\d{4})", RegexOptions.Compiled), 3, 2, 1),
            (new Regex(@"(\d{1,2})\s*thang\s*(\d{1,2})\s*nam\s*(\d{4})", RegexOptions.Compiled), 3, 2, 1),
        ];
        private static readonly Regex NumberToken = new(@"\d[\d.,]*", RegexOptions.Compiled);
        private static readonly Regex ThousandsDots = new(@"^\d{1,3}(\.\d{3})+$", RegexOptions.Compiled);
        private static readonly Regex NaturalChunks = new(@"\d+|\D+", RegexOptions.Compiled);

        public SubmissionDomainService(ISubmissionRepository submissionRepository, IProjectRepository projectRepository,
            IDocumentTypeRepository documentTypeRepository, IDocumentFieldRepository documentFieldRepository)
        {
            _submissionRepository = submissionRepository;
            _projectRepository = projectRepository;
            _documentTypeRepository = documentTypeRepository;
            _documentFieldRepository = documentFieldRepository;
        }

        public async Task<Project> EnsureImportableProjectAsync(int projectId, bool isAdmin)
        {
            var project = await _projectRepository.FindByIdAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureImportable(isAdmin);
            return project;
        }

        // Gọi trong transaction sau khi khoá cặp: khoá dòng Project (cùng khoá Bắt đầu nghiệm thu) rồi đọc lại trạng thái, dự án vừa sang nghiệm thu / hết hạn thì không ghi tiếp
        public async Task EnsureImportableProjectLockedAsync(int projectId, bool isAdmin)
        {
            await _projectRepository.LockAsync(projectId);
            var project = await _projectRepository.FindByIdAsNoTrackingAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureImportable(isAdmin);
        }

        // Gọi trong transaction sau khi khoá cặp và văn bản: khoá dòng Project (cùng khoá Hoàn tất nghiệm thu), nạp lại rồi kiểm lại, dự án vừa Xong / hết hạn thì không ghi tiếp
        public async Task EnsureEditableProjectLockedAsync(Project project, bool isSuperAdmin, bool isAdmin)
        {
            await _projectRepository.LockAsync(project.Id);
            await _projectRepository.ReloadAsync(project);
            project.EnsureEditable(isSuperAdmin, isAdmin);
        }

        public async Task<Project> EnsureProjectExistsAsync(int projectId)
        {
            return await _projectRepository.FindByIdAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
        }

        public async Task<Submission> EnsureSubmissionExistsAsync(int submissionId)
        {
            return await _submissionRepository.FindByIdAsync(submissionId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
        }

        // Gọi trong transaction: khoá dòng văn bản tới khi commit để Check / QA / Xoá cùng văn bản không ghi đè nhau
        public async Task<Submission> EnsureSubmissionExistsForUpdateAsync(int submissionId)
        {
            return await _submissionRepository.FindByIdForUpdateAsync(submissionId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
        }

        public async Task<List<Submission>> GetSubmissionsToDeleteAsync(int projectId, int documentTypeId, List<int> ids)
        {
            var distinctIds = ids.Distinct().ToList();
            if (distinctIds.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chưa chọn văn bản");
            }
            if (distinctIds.Count > SubmissionConst.DELETE_MAX_ITEMS)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Tối đa {SubmissionConst.DELETE_MAX_ITEMS} văn bản mỗi lần");
            }

            var submissions = await _submissionRepository.GetByIdsForUpdateAsync(distinctIds);
            var missingIds = distinctIds.Except(submissions.Select(submission => submission.Id)).ToList();
            if (missingIds.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound, $"Hồ sơ không tồn tại: Id = {string.Join(", ", missingIds)}");
            }
            foreach (var submission in submissions)
            {
                submission.EnsureBelongsTo(projectId, documentTypeId);
            }
            return submissions;
        }

        public static void EnsureCanDelete(bool isAdmin)
        {
            if (!isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ Admin được xoá văn bản");
            }
        }

        public void EnsureCheckedDeletable(List<Submission> submissions, bool isSuperAdmin)
        {
            var checkedIds = submissions.Where(submission => submission.IsChecked()).Select(submission => submission.Id).ToList();
            if (!isSuperAdmin && checkedIds.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionCheckedNotDeletable,
                    $"Không được xoá văn bản đã kiểm tra: Id = {string.Join(", ", checkedIds)}");
            }
        }

        public async Task<Project> EnsureEditableProjectAsync(int projectId, bool isSuperAdmin, bool isAdmin)
        {
            var project = await EnsureProjectExistsAsync(projectId);
            project.EnsureEditable(isSuperAdmin, isAdmin);
            return project;
        }

        public async Task EnsureReadableDocumentTypeAsync(int projectId, int documentTypeId)
        {
            if (await _projectRepository.ExistsActiveDocumentTypeAsync(projectId, documentTypeId))
            {
                return;
            }
            await EnsureProjectExistsAsync(projectId);
            await EnsureDocumentTypeInProjectAsync(projectId, documentTypeId);
        }

        public async Task EnsureDocumentTypeInProjectAsync(int projectId, int documentTypeId)
        {
            if (await _documentTypeRepository.FindByIdAsync(documentTypeId) == null)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotFound);
            }
            if (!await _projectRepository.ExistsDocumentTypeAsync(projectId, documentTypeId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotInProject);
            }
        }

        public Task<List<ProjectDocumentTypeDocumentField>> GetImportMappingsAsync(int projectId, int documentTypeId)
        {
            return _projectRepository.GetDocumentFieldsAsync(projectId, documentTypeId);
        }

        // Bản có tracking của GetImportMappingsAsync, để sửa cột import trong transaction
        public Task<List<ProjectDocumentTypeDocumentField>> GetTrackedImportMappingsAsync(int projectId, int documentTypeId)
        {
            return _projectRepository.GetTrackedDocumentFieldsAsync(projectId, documentTypeId);
        }

        // Trường của loại văn bản theo thứ tự cột trong bảng (OrderTableView, Id), lấy tên và thứ tự cho danh sách ghép cột import
        public Task<List<DocumentField>> GetDocumentFieldsAsync(int documentTypeId)
        {
            return _documentFieldRepository.GetByDocumentTypeIdAsync(documentTypeId);
        }

        public async Task<ProjectDocumentTypeDocumentField> EnsureDocumentFieldInProjectAsync(int projectId, int documentTypeId, int documentFieldId)
        {
            var mappings = await _projectRepository.GetDocumentFieldsAsync(projectId, documentTypeId);
            return mappings.FirstOrDefault(mapping => mapping.DocumentFieldId == documentFieldId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentFieldNotInProject);
        }

        // Một file có thể gắn nhiều văn bản
        public async Task<List<Submission>> EnsureFileUrlExistsAsync(string fileUrl)
        {
            var submissions = await _submissionRepository.GetByFileUrlAsync(fileUrl);
            if (submissions.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
            }
            return submissions;
        }

        public Task LockImportAsync(int projectId, int documentTypeId)
        {
            return _submissionRepository.LockImportAsync(projectId, documentTypeId);
        }

        // Mốc gộp vì import / OCR chỉ đổi ngày của ô, không đổi ngày của văn bản
        public static DateTime? GetVersionDate(Submission submission, IEnumerable<SubmissionData> datas)
        {
            return GetVersionDate(submission.ModifiedDate, submission.CreatedDate, datas.Where(data => !data.Deleted).Select(data => data.ModifiedDate ?? data.CreatedDate));
        }

        // Dùng chung cho API chi tiết (đọc từ DTO) và Check / QA (đọc từ entity) để hai bên luôn ra cùng một mốc
        public static DateTime? GetVersionDate(DateTime? submissionModifiedDate, DateTime? submissionCreatedDate, IEnumerable<DateTime?> dataDates)
        {
            var latestDate = dataDates.Append(submissionModifiedDate).Max();
            return latestDate ?? submissionCreatedDate;
        }

        // Mốc người dùng gửi lên khác mốc hiện tại thì văn bản đã có người khác sửa; mốc đọc dưới khoá văn bản nên so chính xác
        public static void EnsureVersionUnchanged(Submission submission, IEnumerable<SubmissionData> datas, DateTime? versionDate)
        {
            if (versionDate == null)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionVersionRequired);
            }
            if (GetVersionDate(submission, datas) != versionDate)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionChanged);
            }
        }

        public static SubmissionCheckPlan BuildCheckPlan(Submission submission, List<SubmissionDataInput> inputs,
            List<ProjectDocumentTypeDocumentField> mappings, List<SubmissionData> existingDatas,
            string modifiedBy, DateTime modifiedDate)
        {
            if (inputs.GroupBy(input => input.DocumentFieldId).Any(group => group.Count() > 1))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionDataDuplicateField);
            }

            var mappingByFieldId = mappings.ToDictionary(mapping => mapping.DocumentFieldId);
            if (inputs.Any(input => !mappingByFieldId.ContainsKey(input.DocumentFieldId)))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentFieldNotInProject);
            }

            var datasByFieldId = existingDatas
                .GroupBy(data => data.DocumentFieldId)
                .ToDictionary(group => group.Key, group => group.OrderBy(data => data.Id).First());

            var datasToUpdate = new List<SubmissionData>();
            var datasToInsert = new List<SubmissionData>();
            var changes = new List<SubmissionDataChange>();

            foreach (var input in inputs)
            {
                if (datasByFieldId.TryGetValue(input.DocumentFieldId, out var data))
                {
                    var oldData = data.Data;
                    if (data.ChangeData(input.Data, modifiedBy, modifiedDate))
                    {
                        datasToUpdate.Add(data);
                        changes.Add(new SubmissionDataChange(input.DocumentFieldId, oldData, data.Data));
                    }
                    continue;
                }

                var newData = SubmissionImportDomainService.NormalizeImportValue(input.Data);
                if (newData.Length == 0)
                {
                    continue;
                }

                var mapping = mappingByFieldId[input.DocumentFieldId];
                datasToInsert.Add(submission.CreateData(input.DocumentFieldId, newData, mapping.OrderFieldImport, String.Empty, modifiedBy, modifiedDate));
                changes.Add(new SubmissionDataChange(input.DocumentFieldId, String.Empty, newData));
            }

            return new SubmissionCheckPlan(datasToUpdate, datasToInsert, changes);
        }

        // Trả mã cột xuất theo thứ tự EXPORT_COLUMNS, bỏ trùng, không phân biệt hoa thường; mã lạ thì báo lỗi
        public static List<string> NormalizeExportColumns(List<string>? columns)
        {
            var requestedColumns = columns ?? [];
            var invalidColumn = requestedColumns.FirstOrDefault(column => !SubmissionConst.EXPORT_COLUMNS.Contains(column, StringComparer.OrdinalIgnoreCase));
            if (invalidColumn != null)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Cột xuất không hợp lệ: {invalidColumn}");
            }
            return SubmissionConst.EXPORT_COLUMNS.Where(column => requestedColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).ToList();
        }

        // Bật bảng gộp thì tab "Gom hồ sơ" dành riêng cho bảng gộp, không dùng làm tab xuất chính
        public static void EnsureExportSheetNotProfileSummary(string sheetName, bool includeProfileSummary)
        {
            if (includeProfileSummary && string.Equals(sheetName.Trim(), ProfileSummaryConst.SHEET_NAME, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Tab {ProfileSummaryConst.SHEET_NAME} dành cho bảng gộp, hãy chọn tab khác");
            }
        }

        // Khoảng ngày thống kê: thiếu đến ngày thì lấy hôm nay, thiếu từ ngày thì lùi số ngày mặc định; từ ngày sau đến ngày hoặc quá dài thì báo lỗi
        public static (DateTime FromDate, DateTime ToDate) NormalizeStatsDateRange(DateTime? fromDate, DateTime? toDate, DateTime today)
        {
            var normalizedToDate = (toDate ?? today).Date;
            var normalizedFromDate = (fromDate ?? normalizedToDate.AddDays(-(SubmissionConst.QA_STATS_DEFAULT_DAYS - 1))).Date;
            if (normalizedFromDate > normalizedToDate)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Từ ngày không được sau đến ngày");
            }
            if ((normalizedToDate - normalizedFromDate).Days + 1 > SubmissionConst.QA_STATS_MAX_DAYS)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Khoảng thời gian tối đa {SubmissionConst.QA_STATS_MAX_DAYS} ngày");
            }
            return (normalizedFromDate, normalizedToDate);
        }

        public static void EnsureExportStartRowValid(int startRow)
        {
            if (startRow < 1)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Dòng bắt đầu phải từ 1 trở lên");
            }
        }

        // Gộp văn bản thành bảng theo hồ sơ (Hộp + Hồ sơ); hàm thuần, không gọi DB / Google để module đóng gói M2 dùng lại.
        // Mỗi hồ sơ một dòng, sắp tự nhiên theo Hộp rồi Hồ sơ; văn bản trống cả Hộp lẫn Hồ sơ không thuộc hồ sơ nào nên bỏ qua.
        // fieldNames = tên mọi trường của metadata (quyết định cột nào có, trường nào là trường ngày); cột lấy từ trường chỉ có khi metadata có trường trùng tên
        public static ProfileSummaryTable BuildProfileSummary(List<string> fieldNames, List<ProfileSummarySubmission> submissions)
        {
            var normalizedFieldNames = fieldNames.Select(NormalizeName).ToHashSet();
            var dateFieldNames = normalizedFieldNames.Where(name => ProfileSummaryConst.DATE_FIELD_KEYWORDS.Any(name.Contains)).ToHashSet();
            var pageCountFieldName = NormalizeName(ProfileSummaryConst.PAGE_COUNT_FIELD_NAME);
            var fieldColumns = ProfileSummaryConst.FIELD_COLUMNS
                .Select(column => (Column: column, Names: column.AliasNames.Append(column.Header).Select(NormalizeName).ToHashSet()))
                .Where(item => normalizedFieldNames.Overlaps(item.Names))
                .ToList();

            var naturalComparer = Comparer<string>.Create(CompareNatural);
            var profiles = submissions
                .Where(submission => submission.Box.Trim().Length > 0 || submission.ProfileRange.Trim().Length > 0)
                .GroupBy(submission => (Box: submission.Box.Trim().ToLowerInvariant(), Profile: submission.ProfileRange.Trim().ToLowerInvariant()))
                .OrderBy(profile => profile.First().Box.Trim(), naturalComparer)
                .ThenBy(profile => profile.First().ProfileRange.Trim(), naturalComparer)
                .ToList();

            var rows = new List<List<string>>();
            foreach (var profile in profiles)
            {
                var values = profile
                    .SelectMany(submission => submission.Values)
                    .Select(value => (Name: NormalizeName(value.FieldName), Value: value.Value.Trim()))
                    .Where(value => value.Value.Length > 0)
                    .ToList();
                var dates = values
                    .Where(value => dateFieldNames.Contains(value.Name))
                    .Select(value => ParseLooseDate(value.Value))
                    .OfType<DateTime>()
                    .ToList();
                // Số trang lấy từ PageCount, không văn bản nào có thì cộng trường tên "Số trang"
                var pageCount = profile.Sum(submission => submission.PageCount is > 0 ? submission.PageCount.Value : 0);
                var pageCountText = pageCount > 0
                    ? pageCount.ToString(CultureInfo.InvariantCulture)
                    : MergeValues(ProfileSummaryConst.MERGE_SUM, values.Where(value => value.Name == pageCountFieldName).Select(value => value.Value).ToList());

                var first = profile.First();
                var row = new List<string>
                {
                    first.Box.Trim(),
                    first.ProfileRange.Trim(),
                    dates.Count > 0 ? dates.Min().ToString(ProfileSummaryConst.DATE_FORMAT, CultureInfo.InvariantCulture) : String.Empty,
                    dates.Count > 0 ? dates.Max().ToString(ProfileSummaryConst.DATE_FORMAT, CultureInfo.InvariantCulture) : String.Empty,
                    profile.Count().ToString(CultureInfo.InvariantCulture),
                    pageCountText,
                };
                row.AddRange(fieldColumns.Select(item => MergeValues(item.Column.MergeMethod,
                    values.Where(value => item.Names.Contains(value.Name)).Select(value => value.Value).ToList())));
                rows.Add(row);
            }

            List<string> headers = [.. ProfileSummaryConst.FIXED_HEADERS, .. fieldColumns.Select(item => item.Column.Header)];
            List<int> numberColumnIndexes =
            [
                .. ProfileSummaryConst.NUMBER_FIXED_HEADERS.Select(header => ProfileSummaryConst.FIXED_HEADERS.IndexOf(header)),
                .. Enumerable.Range(0, fieldColumns.Count)
                    .Where(index => fieldColumns[index].Column.MergeMethod == ProfileSummaryConst.MERGE_SUM)
                    .Select(index => ProfileSummaryConst.FIXED_HEADERS.Count + index),
            ];
            return new ProfileSummaryTable(headers, rows, numberColumnIndexes);
        }

        // Đọc một ngày trong chuỗi (kể cả khi nằm giữa chữ: "Hà Nội, ngày 12 tháng 11 năm 2024"); năm ngoài 1900–2100 hoặc ngày không có thật thì không đọc được
        public static DateTime? ParseLooseDate(string text)
        {
            var normalized = RemoveDiacritics(text);
            foreach (var (pattern, yearGroup, monthGroup, dayGroup) in DatePatterns)
            {
                var match = pattern.Match(normalized);
                if (!match.Success)
                {
                    continue;
                }

                var year = int.Parse(match.Groups[yearGroup].Value, CultureInfo.InvariantCulture);
                var month = int.Parse(match.Groups[monthGroup].Value, CultureInfo.InvariantCulture);
                var day = int.Parse(match.Groups[dayGroup].Value, CultureInfo.InvariantCulture);
                if (year < ProfileSummaryConst.DATE_MIN_YEAR || year > ProfileSummaryConst.DATE_MAX_YEAR || month < 1 || month > 12
                    || day < 1 || day > DateTime.DaysInMonth(year, month))
                {
                    return null;
                }
                return new DateTime(year, month, day);
            }
            return null;
        }

        // Đọc số đầu tiên trong chuỗi ("1.234" = 1234, "12,5" = 12,5, "12 trang" = 12); dấu cuối cùng là dấu thập phân khi có cả "," và "."
        public static decimal? ParseLooseNumber(string text)
        {
            var match = NumberToken.Match(text);
            if (!match.Success)
            {
                return null;
            }

            var token = match.Value.TrimEnd('.', ',');
            var lastComma = token.LastIndexOf(',');
            var lastDot = token.LastIndexOf('.');
            var decimalIndex = lastComma >= 0 && lastDot >= 0 ? Math.Max(lastComma, lastDot)
                : lastComma >= 0 ? lastComma
                : lastDot >= 0 && !ThousandsDots.IsMatch(token) ? lastDot
                : -1;
            var normalized = decimalIndex < 0
                ? token.Replace(".", "").Replace(",", "")
                : $"{token[..decimalIndex].Replace(".", "").Replace(",", "")}.{token[(decimalIndex + 1)..]}";
            return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;
        }

        // "common" = giá trị gặp nhiều nhất (bằng nhau lấy giá trị gặp trước); "sum" = cộng số đọc được; "join" = tách theo , và ;, bỏ trùng không phân biệt hoa thường, nối "; "
        private static string MergeValues(string mergeMethod, List<string> values)
        {
            switch (mergeMethod)
            {
                case ProfileSummaryConst.MERGE_SUM:
                    var numbers = values.Select(ParseLooseNumber).OfType<decimal>().ToList();
                    return numbers.Count == 0 ? String.Empty : numbers.Sum().ToString("0.##", CultureInfo.InvariantCulture);
                case ProfileSummaryConst.MERGE_JOIN:
                    return string.Join(ProfileSummaryConst.JOIN_SEPARATOR, values
                        .SelectMany(value => value.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        .DistinctBy(value => value, StringComparer.OrdinalIgnoreCase));
                default:
                    return values.GroupBy(value => value).OrderByDescending(group => group.Count()).Select(group => group.Key).FirstOrDefault() ?? String.Empty;
            }
        }

        // So khớp tên trường / cột: bỏ dấu, chữ thường, ký tự khác chữ và số thành khoảng trắng rồi gộp khoảng trắng
        private static string NormalizeName(string name)
        {
            var letters = RemoveDiacritics(name).Select(character => char.IsLetterOrDigit(character) ? character : ' ').ToArray();
            return string.Join(' ', new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private static string RemoveDiacritics(string text)
        {
            var decomposed = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(char.ToLowerInvariant(character));
                }
            }
            return builder.ToString();
        }

        // Sắp tự nhiên: cụm số so theo giá trị ("2" trước "10"), cụm chữ so không phân biệt hoa thường; chuỗi trống đứng đầu
        private static int CompareNatural(string left, string right)
        {
            var leftChunks = NaturalChunks.Matches(left).Select(match => match.Value).ToList();
            var rightChunks = NaturalChunks.Matches(right).Select(match => match.Value).ToList();
            for (var index = 0; index < Math.Min(leftChunks.Count, rightChunks.Count); index++)
            {
                var leftChunk = leftChunks[index];
                var rightChunk = rightChunks[index];
                int result;
                if (char.IsDigit(leftChunk[0]) && char.IsDigit(rightChunk[0]))
                {
                    var leftDigits = leftChunk.TrimStart('0');
                    var rightDigits = rightChunk.TrimStart('0');
                    result = leftDigits.Length != rightDigits.Length ? leftDigits.Length.CompareTo(rightDigits.Length) : string.CompareOrdinal(leftDigits, rightDigits);
                }
                else
                {
                    result = string.Compare(leftChunk, rightChunk, StringComparison.OrdinalIgnoreCase);
                }
                if (result != 0)
                {
                    return result;
                }
            }
            return leftChunks.Count.CompareTo(rightChunks.Count);
        }
    }

    public record SubmissionDataInput(int DocumentFieldId, string Data);

    public record SubmissionDataChange(int DocumentFieldId, string OldData, string NewData);

    public record SubmissionCheckPlan(List<SubmissionData> DatasToUpdate, List<SubmissionData> DatasToInsert,
        List<SubmissionDataChange> Changes)
    {
        public int ChangedDataCount => DatasToUpdate.Count + DatasToInsert.Count;
    }

    public record ProfileSummaryValue(string FieldName, string Value);

    public record ProfileSummarySubmission(string Box, string ProfileRange, int? PageCount, List<ProfileSummaryValue> Values);

    public record ProfileSummaryTable(List<string> Headers, List<List<string>> Rows, List<int> NumberColumnIndexes);
}
