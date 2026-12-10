using sh.be.domain.Base.Models;
using sh.be.domain.Module.Construction.DocumentFields.Entities;
using sh.be.domain.Module.Construction.DocumentFields.Services;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace sh.be.domain.Module.Construction.Submissions.Services
{
    public static class SubmissionImportDomainService
    {
        public static void EnsureHasData(SheetTable table)
        {
            if (table.Rows.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportSheetEmpty);
            }
        }

        public static void EnsureNoDuplicateKeys(SheetTable table, SubmissionImportColumns columns)
        {
            var duplicatedKeyMessages = GetRowsWithFileName(table, columns)
                .GroupBy(columns.BuildKey)
                .Where(group => group.Count() > 1)
                .Select(group =>
                {
                    var firstRow = group.First();
                    var sheetRowNumbers = string.Join(", ", group.Select(row => row.SheetRowNumber));
                    return $"Tên file: {columns.GetFileName(firstRow)}, Hộp: {columns.GetBox(firstRow)}, Hồ sơ: {columns.GetProfileRange(firstRow)} "
                        + $"xuất hiện {group.Count()} lần (dòng {sheetRowNumbers})";
                })
                .ToList();

            if (duplicatedKeyMessages.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportDuplicateSubmissionKey, string.Join(" | ", duplicatedKeyMessages));
            }
        }

        public static void EnsureFileUrlsPresent(SheetTable table, SubmissionImportColumns columns)
        {
            if (!columns.FileUrlColumnIndex.HasValue)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportColumnNotFound, "Chưa nhập tên cột link file");
            }

            var missingFileUrlRowNumbers = GetRowsWithFileName(table, columns)
                .Where(row => columns.GetFileUrl(row).Length == 0)
                .Select(row => row.SheetRowNumber)
                .ToList();

            if (missingFileUrlRowNumbers.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportFileUrlMissing,
                    $"Thiếu link file ở dòng: {string.Join(", ", missingFileUrlRowNumbers)}");
            }
        }

        // Ô ghép vào trường dài quá độ dài cột thì dừng cả lượt import, báo địa chỉ ô (tối đa vài ô đầu), không lưu gì
        public static void EnsureCellsWithinLength(SheetTable table, SubmissionImportColumns columns, IEnumerable<int> columnIndexes)
        {
            var distinctColumnIndexes = columnIndexes.Distinct().ToList();
            var tooLongCells = GetRowsWithFileName(table, columns)
                .SelectMany(row => distinctColumnIndexes
                    .Where(columnIndex => GetImportCell(row, columnIndex).Length > SubmissionConst.FIELD_DATA_MAX_LENGTH)
                    .Select(columnIndex => BuildSheetCellAddress(columnIndex, row.SheetRowNumber)))
                .ToList();
            if (tooLongCells.Count == 0)
            {
                return;
            }

            var hiddenCount = tooLongCells.Count - SubmissionConst.FIELD_DATA_TOO_LONG_CELLS_SHOWN;
            throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionDataTooLong,
                $"Ô dài quá {SubmissionConst.FIELD_DATA_MAX_LENGTH} ký tự: {string.Join(", ", tooLongCells.Take(SubmissionConst.FIELD_DATA_TOO_LONG_CELLS_SHOWN))}"
                + (hiddenCount > 0 ? $" và {hiddenCount} ô khác" : String.Empty));
        }

        public static AppendImportPlan BuildAppendPlan(SheetTable table, SubmissionImportColumns columns, List<MappedImportColumn> mappedColumns,
            List<ExistingSubmissionSnapshot> snapshots, int projectId, int documentTypeId, string? importedBy, DateTime importedDate)
        {
            EnsureCellsWithinLength(table, columns, mappedColumns.Select(column => column.ColumnIndex));
            var existingKeys = snapshots.Select(snapshot => snapshot.BuildKey()).ToHashSet();

            var newSubmissions = MapRows(table.Rows, row =>
                {
                    var fileName = columns.GetFileName(row);
                    if (fileName.Length == 0 || existingKeys.Contains(columns.BuildKey(row)))
                    {
                        return null;
                    }

                    var submission = Submission.Create(projectId, documentTypeId, fileName, columns.GetProfileRange(row), columns.GetBox(row),
                        columns.GetFileUrl(row), importedBy, importedDate, columns.GetPageCount(row));
                    var datas = mappedColumns
                        .Select(column => submission.CreateData(column.DocumentFieldId, GetImportCell(row, column.ColumnIndex), column.IndexRow,
                            BuildSheetCellAddress(column.ColumnIndex, row.SheetRowNumber), importedBy, importedDate))
                        .ToList();
                    return new NewSubmissionDraft(submission, datas);
                })
                .OfType<NewSubmissionDraft>()
                .ToList();

            var newDatas = newSubmissions.SelectMany(draft => draft.Datas).ToList();
            var distinctSheetKeyCount = GetRowsWithFileName(table, columns).Select(columns.BuildKey).Distinct().Count();
            var existingFileNames = snapshots.Select(snapshot => snapshot.FileName.Trim().ToLowerInvariant()).ToHashSet();
            var fileNameOnlyMatchCount = newSubmissions.Count(draft => existingFileNames.Contains(draft.Submission.FileName.Trim().ToLowerInvariant()));

            return new AppendImportPlan(newSubmissions, mappedColumns.Count, newDatas.Count, newDatas.Count(data => data.Data.Length > 0),
                snapshots.Count, distinctSheetKeyCount, newSubmissions.Count(draft => draft.Submission.PageCount.HasValue), fileNameOnlyMatchCount);
        }

        public static BlankImportPlan BuildBlankPlan(SheetTable table, SubmissionImportColumns columns, List<MappedImportColumn> mappedColumns,
            List<ExistingSubmissionSnapshot> snapshots, List<SubmissionData> existingDatas, int projectId, int documentTypeId,
            string? importedBy, DateTime importedDate)
        {
            EnsureCellsWithinLength(table, columns, mappedColumns.Select(column => column.ColumnIndex));
            var snapshotsByKey = ToSnapshotsByKey(snapshots);
            var existingDatasByField = ToDatasByField(existingDatas);

            var rowChanges = MapRows(table.Rows, row =>
            {
                var changes = new RowDataChanges();
                if (!TryFindSnapshot(row, columns, snapshotsByKey, out var snapshot))
                {
                    changes.IsUnmatched = columns.GetFileName(row).Length > 0;
                    return changes;
                }

                changes.Snapshot = snapshot;
                foreach (var column in mappedColumns)
                {
                    var value = GetImportCell(row, column.ColumnIndex);
                    if (value.Length == 0)
                    {
                        continue;
                    }

                    var indexGoogleSheet = BuildSheetCellAddress(column.ColumnIndex, row.SheetRowNumber);
                    if (existingDatasByField.TryGetValue((snapshot.Id, column.DocumentFieldId), out var existingData))
                    {
                        if (existingData.FillIfBlank(value, indexGoogleSheet, importedBy, importedDate))
                        {
                            changes.DatasToUpdate.Add(existingData);
                        }
                        continue;
                    }

                    changes.DatasToInsert.Add(SubmissionData.Create(snapshot.Id, projectId, documentTypeId, column.DocumentFieldId, value,
                        column.IndexRow, indexGoogleSheet, importedBy, importedDate));
                }
                return changes;
            });

            return new BlankImportPlan(
                rowChanges.SelectMany(changes => changes.DatasToUpdate).ToList(),
                rowChanges.SelectMany(changes => changes.DatasToInsert).ToList(),
                mappedColumns.Count,
                ToChangedCheckedSubmissions(rowChanges),
                rowChanges.Count(changes => changes.IsUnmatched),
                GetRowsWithFileName(table, columns).Count());
        }

        public static OverwriteImportPlan BuildOverwritePlan(SheetTable table, SubmissionImportColumns columns, int columnImportIndex,
            ProjectDocumentTypeDocumentField mapping, List<ExistingSubmissionSnapshot> snapshots, List<SubmissionData> existingDatas,
            bool overwriteChecked, string? importedBy, DateTime importedDate)
        {
            EnsureCellsWithinLength(table, columns, [columnImportIndex]);
            var snapshotsByKey = ToSnapshotsByKey(snapshots);
            var existingDatasByField = ToDatasByField(existingDatas);

            var rowChanges = MapRows(table.Rows, row =>
            {
                var changes = new RowDataChanges();
                var value = GetImportCell(row, columnImportIndex);
                var isMatched = TryFindSnapshot(row, columns, snapshotsByKey, out var snapshot);
                changes.IsUnmatched = !isMatched && columns.GetFileName(row).Length > 0;
                if (value.Length == 0 || !isMatched)
                {
                    return changes;
                }

                changes.Snapshot = snapshot;
                if (snapshot.IsChecked() && !overwriteChecked)
                {
                    changes.IsSkippedChecked = true;
                    return changes;
                }

                if (existingDatasByField.TryGetValue((snapshot.Id, mapping.DocumentFieldId), out var existingData))
                {
                    var oldData = existingData.Data;
                    if (existingData.Overwrite(value, importedBy, importedDate))
                    {
                        changes.DatasToUpdate.Add(existingData);
                        changes.Changes.Add(new OverwriteChange(snapshot.Id, snapshot.FileName, mapping.DocumentFieldId, oldData, existingData.Data));
                    }
                    return changes;
                }

                var newData = SubmissionData.Create(snapshot.Id, mapping.ProjectId, mapping.DocumentTypeId, mapping.DocumentFieldId, value,
                    mapping.OrderFieldImport, null, importedBy, importedDate);
                changes.DatasToInsert.Add(newData);
                changes.Changes.Add(new OverwriteChange(snapshot.Id, snapshot.FileName, mapping.DocumentFieldId, String.Empty, newData.Data));
                return changes;
            });

            return new OverwriteImportPlan(
                rowChanges.SelectMany(changes => changes.DatasToUpdate).ToList(),
                rowChanges.SelectMany(changes => changes.DatasToInsert).ToList(),
                rowChanges.SelectMany(changes => changes.Changes).ToList(),
                rowChanges.Count(changes => changes.IsSkippedChecked),
                ToChangedCheckedSubmissions(rowChanges),
                rowChanges.Count(changes => changes.IsUnmatched),
                GetRowsWithFileName(table, columns).Count());
        }

        // Id văn bản đã QA phải QA lại vì import đổi ô; dự án không QA không đổi trạng thái nên rỗng
        public static List<int> GetReQaSubmissionIds(List<ChangedCheckedSubmission> changedCheckedSubmissions, bool isQaEnabled)
        {
            return isQaEnabled
                ? changedCheckedSubmissions.Where(submission => submission.NeedsQaAgain).Select(submission => submission.Id).ToList()
                : [];
        }

        // Số văn bản đã QA phải QA lại vì import đổi ô
        public static int CountReQa(List<ChangedCheckedSubmission> changedCheckedSubmissions, bool isQaEnabled)
        {
            return GetReQaSubmissionIds(changedCheckedSubmissions, isQaEnabled).Count;
        }

        // Phần audit của lượt import: văn bản đã kiểm bị đổi ô (tối đa IMPORT_AUDIT_CHANGED_CHECKED_MAX phần tử đầu kèm tổng số) và số văn bản đã QA phải QA lại
        public static ChangedCheckedAudit BuildChangedCheckedAudit(List<ChangedCheckedSubmission> changedCheckedSubmissions, bool isQaEnabled)
        {
            return new ChangedCheckedAudit(
                CountReQa(changedCheckedSubmissions, isQaEnabled),
                changedCheckedSubmissions.Count,
                changedCheckedSubmissions.Take(SubmissionConst.IMPORT_AUDIT_CHANGED_CHECKED_MAX).ToList());
        }

        // Gom ô sắp ghi nằm ngoài danh mục của trường kiểu danh mục (so khớp sau trim, không phân biệt hoa thường); ô trống không tính
        public static List<OutOfEnumField> FindOutOfEnumFields(List<SubmissionData> datas, Dictionary<int, EnumFieldValues> enumFieldValues)
        {
            return datas
                .Where(data => !String.IsNullOrWhiteSpace(data.Data) && enumFieldValues.ContainsKey(data.DocumentFieldId))
                .GroupBy(data => data.DocumentFieldId)
                .Select(group =>
                {
                    var enumField = enumFieldValues[group.Key];
                    var knownValues = enumField.Values.ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var outOfEnumValues = group.Select(data => data.Data.Trim()).Where(value => !knownValues.Contains(value)).ToList();
                    return new OutOfEnumField(group.Key, enumField.FieldName, outOfEnumValues.Count,
                        outOfEnumValues.Distinct(StringComparer.OrdinalIgnoreCase).Take(DocumentFieldConst.ENUM_OUT_OF_ENUM_SAMPLE_COUNT).ToList());
                })
                .Where(outOfEnumField => outOfEnumField.Count > 0)
                .OrderBy(outOfEnumField => outOfEnumField.DocumentFieldId)
                .ToList();
        }

        public static SubmissionImportColumns ResolveColumns(IReadOnlyList<string> headers, string fileColumn, string? profileRangeColumn,
            string? boxColumn, string? fileUrlColumn, string? pageCountColumn = null)
        {
            EnsureColumnNameEntered(fileColumn, "tên file");

            var missingColumns = new List<string>();
            var fileNameColumnIndex = FindColumn(headers, fileColumn, missingColumns);
            var profileRangeColumnIndex = FindColumn(headers, profileRangeColumn, missingColumns);
            var boxColumnIndex = FindColumn(headers, boxColumn, missingColumns);
            var fileUrlColumnIndex = FindColumn(headers, fileUrlColumn, missingColumns);
            var pageCountColumnIndex = FindColumn(headers, pageCountColumn, missingColumns);
            EnsureNoMissingColumns(missingColumns);

            return new SubmissionImportColumns(fileNameColumnIndex!.Value, profileRangeColumnIndex, boxColumnIndex, fileUrlColumnIndex,
                pageCountColumnIndex);
        }

        // Cột ghi đè là cột đã ghép của chính trường đó (không dò lại theo tên, nên tên cột trùng vẫn đọc đúng cột); tên cột gửi lên phải khớp header của cột ấy
        public static int ResolveOverwriteColumn(IReadOnlyList<string> headers, List<MappedImportColumn> mappedColumns, List<DocumentField> fields,
            int documentFieldId, string columnImport)
        {
            EnsureColumnNameEntered(columnImport, "dữ liệu");

            var fieldName = fields.FirstOrDefault(field => field.Id == documentFieldId)?.Name ?? documentFieldId.ToString();
            var mappedColumn = mappedColumns.FirstOrDefault(column => column.DocumentFieldId == documentFieldId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportColumnNotFound,
                    $"Chưa ghép cột cho trường {fieldName}. Hãy ghép ở bước Ghép trường.");
            if (!DocumentFieldDomainService.IsFieldImportMatch(columnImport, headers[mappedColumn.ColumnIndex]))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportColumnNotFound,
                    $"Cột ghi đè {columnImport.Trim()} không phải cột đã ghép của trường {fieldName}. Hãy ghép ở bước Ghép trường.");
            }

            return mappedColumn.ColumnIndex;
        }

        public static List<MappedImportColumn> ResolveMappedColumns(IReadOnlyList<string> headers,
            List<ProjectDocumentTypeDocumentField> mappings)
        {
            var orderedMappings = mappings
                .Where(mapping => !string.IsNullOrWhiteSpace(mapping.FieldImport))
                .OrderBy(mapping => mapping.OrderFieldImport)
                .ThenBy(mapping => mapping.DocumentFieldId)
                .ToList();
            var headerIndexesByKey = headers
                .Select((header, index) => (Key: DocumentFieldDomainService.ToFieldImportMatchKey(header), Index: index))
                .Where(header => header.Key.Length > 0)
                .GroupBy(header => header.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Select(header => header.Index).ToList(), StringComparer.OrdinalIgnoreCase);
            var duplicatedHeaderMessages = orderedMappings
                .GroupBy(mapping => DocumentFieldDomainService.ToFieldImportMatchKey(mapping.FieldImport), StringComparer.OrdinalIgnoreCase)
                .Select(group => (MappingCount: group.Count(), HeaderIndexes: headerIndexesByKey.GetValueOrDefault(group.Key)))
                .Where(group => group.HeaderIndexes != null && group.HeaderIndexes.Count > group.MappingCount)
                .Select(group => $"Cột {headers[group.HeaderIndexes![0]]} xuất hiện {group.HeaderIndexes.Count} lần nhưng chỉ cấu hình {group.MappingCount} trường")
                .ToList();
            if (duplicatedHeaderMessages.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportNotEnoughFieldMapping, string.Join(" | ", duplicatedHeaderMessages));
            }

            var mappedColumns = new List<MappedImportColumn>();
            var usedHeaderCountByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var mapping in orderedMappings)
            {
                var key = DocumentFieldDomainService.ToFieldImportMatchKey(mapping.FieldImport);
                var usedHeaderCount = usedHeaderCountByKey.GetValueOrDefault(key);
                if (!headerIndexesByKey.TryGetValue(key, out var headerIndexes) || usedHeaderCount >= headerIndexes.Count)
                {
                    continue;
                }

                usedHeaderCountByKey[key] = usedHeaderCount + 1;
                mappedColumns.Add(new MappedImportColumn(mapping.DocumentFieldId, headerIndexes[usedHeaderCount], mappedColumns.Count + 1));
            }
            return mappedColumns;
        }

        // Bỏ ở 2 đầu khoảng trắng và ký tự vô hình U+200B / U+FEFF (string.Trim không bỏ 2 ký tự này); chữ "null" / "undefined" là dữ liệu thật; mọi chỗ đọc ô import đều qua đây
        public static string NormalizeImportValue(string value)
        {
            if (String.IsNullOrEmpty(value))
            {
                return String.Empty;
            }

            var start = 0;
            var end = value.Length;
            while (start < end && IsBlankImportChar(value[start]))
            {
                start++;
            }
            while (end > start && IsBlankImportChar(value[end - 1]))
            {
                end--;
            }
            return value[start..end];
        }

        private static bool IsBlankImportChar(char character)
        {
            return char.IsWhiteSpace(character) || character == '\u200B' || character == '\uFEFF';
        }

        public static string GetImportCell(SheetRow row, int columnIndex)
        {
            return NormalizeImportValue(row.GetCell(columnIndex));
        }

        // "Bắt đầu đọc từ cột" (tính từ 1): header các cột đứng trước thành rỗng nhưng giữ nguyên vị trí cột, nên cột nào cũng chỉ tìm được từ cột bắt đầu trở đi
        public static List<string> ApplyStartColumn(IReadOnlyList<string> headers, int startColumn)
        {
            if (startColumn < 1)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Cột bắt đầu phải từ 1");
            }

            if (startColumn > headers.Count)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Sheet chỉ có {headers.Count} cột");
            }

            return headers.Select((header, index) => index < startColumn - 1 ? String.Empty : header).ToList();
        }

        // Import nào cũng phải ghép đủ mọi trường của cặp với một cột có trên sheet, không bỏ qua êm trường thiếu cột
        public static void EnsureAllFieldsMapped(List<DocumentField> fields, List<ProjectDocumentTypeDocumentField> mappings,
            List<MappedImportColumn> mappedColumns)
        {
            var configuredFieldIds = mappings.Select(mapping => mapping.DocumentFieldId).ToHashSet();
            var configuredFields = fields.Where(field => configuredFieldIds.Contains(field.Id)).ToList();
            if (configuredFields.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Loại văn bản chưa có trường nào");
            }

            var mappedFieldIds = mappedColumns.Select(column => column.DocumentFieldId).ToHashSet();
            var unmappedFieldNames = configuredFields
                .Where(field => !mappedFieldIds.Contains(field.Id))
                .Select(field => field.Name)
                .ToList();
            if (unmappedFieldNames.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportColumnNotFound,
                    $"Chưa ghép đủ cột cho trường: {string.Join(", ", unmappedFieldNames)}. Hãy ghép ở bước Ghép trường.");
            }
        }

        // Mỗi trường của cặp nhận một cột: header khớp tên cột đang lưu trước, không có thì header khớp tên trường; mỗi header dùng tối đa một lần.
        // Duyệt theo OrderFieldImport như import, trả theo thứ tự cột trong bảng (OrderTableView, Id)
        public static List<ImportFieldHeaderMatch> MatchFieldHeaders(List<ProjectDocumentTypeDocumentField> mappings, List<DocumentField> fields,
            List<string> headers)
        {
            var fieldsById = fields.ToDictionary(field => field.Id);
            var mappingsByFieldId = mappings
                .Where(mapping => fieldsById.ContainsKey(mapping.DocumentFieldId))
                .ToDictionary(mapping => mapping.DocumentFieldId);
            var usedColumnIndexes = new HashSet<int>();
            var matchedColumnIndexByFieldId = new Dictionary<int, int>();

            int? FindUnusedColumnIndex(string expectedHeader)
            {
                for (var index = 0; index < headers.Count; index++)
                {
                    if (!usedColumnIndexes.Contains(index) && DocumentFieldDomainService.IsFieldImportMatch(expectedHeader, headers[index]))
                    {
                        return index;
                    }
                }
                return null;
            }

            foreach (var mapping in mappingsByFieldId.Values.OrderBy(mapping => mapping.OrderFieldImport).ThenBy(mapping => mapping.DocumentFieldId))
            {
                var columnIndex = FindUnusedColumnIndex(mapping.FieldImport) ?? FindUnusedColumnIndex(fieldsById[mapping.DocumentFieldId].Name);
                if (columnIndex.HasValue)
                {
                    usedColumnIndexes.Add(columnIndex.Value);
                    matchedColumnIndexByFieldId[mapping.DocumentFieldId] = columnIndex.Value;
                }
            }

            return fields
                .Where(field => mappingsByFieldId.ContainsKey(field.Id))
                .Select(field =>
                {
                    int? matchedColumnIndex = matchedColumnIndexByFieldId.TryGetValue(field.Id, out var columnIndex) ? columnIndex : null;
                    return new ImportFieldHeaderMatch(field.Id, field.Name, mappingsByFieldId[field.Id].FieldImport,
                        matchedColumnIndex.HasValue ? headers[matchedColumnIndex.Value] : String.Empty, matchedColumnIndex);
                })
                .ToList();
        }

        // Bộ ghép lưu cho dự án phải đủ mọi trường của cặp, mỗi trường một cột, không trường hay cột nào lặp
        public static void EnsureValidFieldMappingChoices(List<ProjectDocumentTypeDocumentField> mappings, List<DocumentField> fields,
            List<ImportFieldMappingChoice> choices, int startColumn)
        {
            if (choices.GroupBy(choice => choice.DocumentFieldId).Any(group => group.Count() > 1))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Trường gửi trùng");
            }

            var configuredFieldIds = mappings.Select(mapping => mapping.DocumentFieldId).ToHashSet();
            if (choices.Any(choice => !configuredFieldIds.Contains(choice.DocumentFieldId)))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentFieldNotInProject);
            }

            var unchosenFieldNames = fields
                .Where(field => configuredFieldIds.Contains(field.Id))
                .Where(field => !choices.Any(choice => choice.DocumentFieldId == field.Id && choice.FieldImport.Length > 0 && choice.ColumnIndex >= 0))
                .Select(field => field.Name)
                .ToList();
            if (unchosenFieldNames.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Chưa chọn cột cho trường: {string.Join(", ", unchosenFieldNames)}");
            }

            if (choices.Any(choice => choice.ColumnIndex < startColumn - 1))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Cột được ghép phải nằm từ cột bắt đầu đọc ({startColumn})");
            }

            var fieldNamesById = fields.ToDictionary(field => field.Id, field => field.Name);
            var duplicatedColumnMessages = choices
                .GroupBy(choice => choice.ColumnIndex)
                .Where(group => group.Count() > 1)
                .Select(group => $"Cột {group.First().FieldImport} được ghép cho nhiều trường: {string.Join(", ", group.Select(choice => fieldNamesById.GetValueOrDefault(choice.DocumentFieldId)))}")
                .ToList();
            if (duplicatedColumnMessages.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, string.Join(" | ", duplicatedColumnMessages));
            }
        }

        public static string BuildSubmissionKey(string fileName, string profileRange, string box)
        {
            return string.Join(SubmissionConst.KEY_SEPARATOR,
                fileName.Trim().ToLowerInvariant(),
                profileRange.Trim().ToLowerInvariant(),
                box.Trim().ToLowerInvariant());
        }

        public static string BuildSheetCellAddress(int columnIndex, int sheetRowNumber)
        {
            return $"{GetColumnLetter(columnIndex)}{sheetRowNumber}";
        }

        public static void EnsureValidExcelFile(string fileName, long length)
        {
            if (!fileName.EndsWith(SubmissionConst.IMPORT_EXCEL_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportFileInvalid, "Chỉ nhận file Excel .xlsx");
            }
            if (length <= 0 || length > SubmissionConst.IMPORT_EXCEL_MAX_BYTES)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportFileInvalid,
                    $"File rỗng hoặc vượt quá {SubmissionConst.IMPORT_EXCEL_MAX_BYTES / 1024 / 1024} MB");
            }
        }

        public static void EnsureAnySheetHasHeader(List<List<string>> sheetHeaders)
        {
            if (!sheetHeaders.Any(headers => headers.Count > 0))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportFileInvalid, "File không có sheet nào có dòng tiêu đề");
            }
        }

        // Key chứa userId để chỉ người tải mới đọc lại được file; tên file gốc (đã làm sạch) nằm cuối key để job và audit lấy lại tên.
        public static string BuildExcelFileKey(string userId, DateTime uploadedDate, string fileName)
        {
            var safeFileName = string.Join("_", fileName.Split([.. Path.GetInvalidFileNameChars(), '/', '\\'])).Trim();
            return $"{SubmissionConst.IMPORT_OBJECT_KEY_PREFIX}/{uploadedDate:yyyyMMdd}/{userId}/{Guid.NewGuid():N}/{safeFileName}";
        }

        public static string GetExcelFileName(string fileKey)
        {
            return fileKey[(fileKey.LastIndexOf('/') + 1)..];
        }

        // fileKey đi qua FE: chỉ nhận đúng dạng {prefix}/{yyyyMMdd}/{userId}/{guid}/{tên file} của chính người gọi, không cho đoán key đọc file người khác.
        public static void EnsureExcelFileOwnedBy(string fileKey, string userId)
        {
            var keyPrefix = $"{SubmissionConst.IMPORT_OBJECT_KEY_PREFIX}/";
            var keyParts = fileKey.StartsWith(keyPrefix, StringComparison.Ordinal) ? fileKey[keyPrefix.Length..].Split('/') : [];
            if (keyParts.Length != SubmissionConst.IMPORT_EXCEL_FILE_KEY_PART_COUNT || keyParts[SubmissionConst.IMPORT_EXCEL_FILE_KEY_USER_ID_INDEX] != userId)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportFileInvalid, "File không tồn tại hoặc đã hết hạn");
            }
        }

        public static void EnsureExcelRowLimit(SheetTable table)
        {
            if (table.Rows.Count > SubmissionConst.IMPORT_EXCEL_MAX_ROWS)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportFileInvalid,
                    $"Sheet có {table.Rows.Count} dòng dữ liệu, vượt quá giới hạn {SubmissionConst.IMPORT_EXCEL_MAX_ROWS} dòng");
            }
        }

        private static string GetColumnLetter(int columnIndex)
        {
            var columnLetter = new StringBuilder();
            var columnNumber = columnIndex + 1;
            while (columnNumber > 0)
            {
                var letterIndex = (columnNumber - 1) % SubmissionConst.EXCEL_COLUMN_ALPHABET_LENGTH;
                columnLetter.Insert(0, (char)('A' + letterIndex));
                columnNumber = (columnNumber - 1) / SubmissionConst.EXCEL_COLUMN_ALPHABET_LENGTH;
            }
            return columnLetter.ToString();
        }

        private static void EnsureColumnNameEntered(string? columnName, string columnDescription)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportColumnNotFound, $"Chưa nhập tên cột {columnDescription}");
            }
        }

        private static int? FindColumn(IReadOnlyList<string> headers, string? columnName, List<string> missingColumns)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                return null;
            }

            for (var index = 0; index < headers.Count; index++)
            {
                if (DocumentFieldDomainService.IsFieldImportMatch(columnName, headers[index]))
                {
                    return index;
                }
            }

            missingColumns.Add(columnName.Trim());
            return null;
        }

        private static void EnsureNoMissingColumns(List<string> missingColumns)
        {
            if (missingColumns.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportColumnNotFound,
                    $"Không tìm thấy cột: {string.Join(", ", missingColumns)}");
            }
        }

        private static IEnumerable<SheetRow> GetRowsWithFileName(SheetTable table, SubmissionImportColumns columns)
        {
            return table.Rows.Where(row => columns.GetFileName(row).Length > 0);
        }

        private static Dictionary<string, ExistingSubmissionSnapshot> ToSnapshotsByKey(List<ExistingSubmissionSnapshot> snapshots)
        {
            return snapshots
                .GroupBy(snapshot => snapshot.BuildKey())
                .ToDictionary(group => group.Key, group => group.MinBy(snapshot => snapshot.Id)!);
        }

        private static Dictionary<(int SubmissionId, int DocumentFieldId), SubmissionData> ToDatasByField(List<SubmissionData> datas)
        {
            return datas
                .GroupBy(data => (data.SubmissionId, data.DocumentFieldId))
                .ToDictionary(group => group.Key, group => group.MinBy(data => data.Id)!);
        }

        private static bool TryFindSnapshot(SheetRow row, SubmissionImportColumns columns,
            Dictionary<string, ExistingSubmissionSnapshot> snapshotsByKey, out ExistingSubmissionSnapshot snapshot)
        {
            snapshot = null!;
            return columns.GetFileName(row).Length > 0 && snapshotsByKey.TryGetValue(columns.BuildKey(row), out snapshot!);
        }

        // Văn bản đã kiểm có ít nhất một ô được ghi trong lượt import này
        private static List<ChangedCheckedSubmission> ToChangedCheckedSubmissions(RowDataChanges[] rowChanges)
        {
            return rowChanges
                .Where(changes => changes.Snapshot is { } snapshot && snapshot.IsChecked() && changes.ChangedCount > 0)
                .Select(changes => new ChangedCheckedSubmission(changes.Snapshot!.Id, changes.Snapshot.FileName, changes.ChangedCount, changes.Snapshot.StatusQa))
                .ToList();
        }

        private static TResult[] MapRows<TResult>(IReadOnlyList<SheetRow> rows, Func<SheetRow, TResult> mapRow)
        {
            var results = new TResult[rows.Count];
            if (rows.Count >= SubmissionConst.PARALLEL_ROW_THRESHOLD)
            {
                Parallel.For(0, rows.Count, index => results[index] = mapRow(rows[index]));
                return results;
            }

            for (var index = 0; index < rows.Count; index++)
            {
                results[index] = mapRow(rows[index]);
            }
            return results;
        }

        private class RowDataChanges
        {
            public List<SubmissionData> DatasToUpdate { get; } = new();
            public List<SubmissionData> DatasToInsert { get; } = new();
            public List<OverwriteChange> Changes { get; } = new();
            public bool IsSkippedChecked { get; set; }
            public bool IsUnmatched { get; set; }
            public ExistingSubmissionSnapshot? Snapshot { get; set; }
            public int ChangedCount => DatasToUpdate.Count + DatasToInsert.Count;
        }
    }

    public record SubmissionImportColumns(int FileNameColumnIndex, int? ProfileRangeColumnIndex, int? BoxColumnIndex, int? FileUrlColumnIndex,
        int? PageCountColumnIndex = null)
    {
        // Số nguyên không dấu hoặc có dấu phân cách nghìn đúng nhóm 3 chữ số ("1234", "1.234", "1,234"); "12,5" / "12.5" là số lẻ nên không khớp
        private static readonly Regex PageCountRegex = new(@"^(\d+|\d{1,3}(\.\d{3})+|\d{1,3}(,\d{3})+)$", RegexOptions.Compiled);

        public string GetFileName(SheetRow row)
        {
            return SubmissionImportDomainService.GetImportCell(row, FileNameColumnIndex);
        }

        public string GetProfileRange(SheetRow row)
        {
            return GetOptionalCell(row, ProfileRangeColumnIndex);
        }

        public string GetBox(SheetRow row)
        {
            return GetOptionalCell(row, BoxColumnIndex);
        }

        public string GetFileUrl(SheetRow row)
        {
            return GetOptionalCell(row, FileUrlColumnIndex);
        }

        // null khi không ghép cột, ô trống hoặc ô không phải số nguyên từ 1 đến PAGE_COUNT_MAX (ô sai bị bỏ qua, không báo lỗi)
        public int? GetPageCount(SheetRow row)
        {
            return PageCountColumnIndex.HasValue ? ParsePageCount(SubmissionImportDomainService.GetImportCell(row, PageCountColumnIndex.Value)) : null;
        }

        public string BuildKey(SheetRow row)
        {
            return SubmissionImportDomainService.BuildSubmissionKey(GetFileName(row), GetProfileRange(row), GetBox(row));
        }

        private static int? ParsePageCount(string value)
        {
            if (!PageCountRegex.IsMatch(value))
            {
                return null;
            }

            var digits = value.Replace(".", String.Empty).Replace(",", String.Empty);
            return int.TryParse(digits, out var pageCount) && pageCount is >= 1 and <= SubmissionConst.PAGE_COUNT_MAX ? pageCount : null;
        }

        private static string GetOptionalCell(SheetRow row, int? columnIndex)
        {
            return columnIndex.HasValue ? SubmissionImportDomainService.GetImportCell(row, columnIndex.Value) : String.Empty;
        }
    }

    public record MappedImportColumn(int DocumentFieldId, int ColumnIndex, int IndexRow);

    public record ImportFieldHeaderMatch(int DocumentFieldId, string Name, string FieldImport, string MatchedHeader, int? MatchedColumnIndex);

    public record ImportFieldMappingChoice(int DocumentFieldId, string FieldImport, int? ColumnIndex);

    public record ExistingSubmissionSnapshot(int Id, string FileName, string ProfileRange, string Box, int StatusCheck, int StatusQa)
    {
        public string BuildKey()
        {
            return SubmissionImportDomainService.BuildSubmissionKey(FileName, ProfileRange, Box);
        }

        public bool IsChecked()
        {
            return StatusCheck == SubmissionConst.CHECKED;
        }
    }

    public record NewSubmissionDraft(Submission Submission, List<SubmissionData> Datas)
    {
        public List<SubmissionData> AssignDatasToSubmission()
        {
            foreach (var data in Datas)
            {
                data.AssignSubmission(Submission.Id);
            }
            return Datas;
        }
    }

    public record OutOfEnumField(int DocumentFieldId, string Name, int Count, List<string> Samples);

    // Kế hoạch import: số văn bản bị ghi (thêm mới hoặc đổi ô) để báo tiến độ
    public interface IImportPlan
    {
        int ChangedSubmissionCount { get; }
    }

    public record AppendImportPlan(List<NewSubmissionDraft> NewSubmissions, int MappedFieldCount, int NewDataCount,
        int NonEmptyCellCount, int ExistingSubmissionCount, int DistinctSheetKeyCount, int PageCountRowCount, int FileNameOnlyMatchCount) : IImportPlan
    {
        public List<SubmissionData> ChangedDatas => NewSubmissions.SelectMany(draft => draft.Datas).ToList();

        public int ChangedSubmissionCount => NewSubmissions.Count;

        public bool HasChanges => NewSubmissions.Count > 0;
    }

    // Văn bản đã kiểm bị import đổi ô; OldStatusQa khác Chờ QA thì phải QA lại (Task 77.1)
    public record ChangedCheckedSubmission(int Id, string FileName, int ChangedCount, int OldStatusQa)
    {
        [JsonIgnore]
        public bool NeedsQaAgain => OldStatusQa != SubmissionConst.QA_NOT_REVIEWED;
    }

    public record ChangedCheckedAudit(int ReQaCount, int ChangedCheckedTotal, List<ChangedCheckedSubmission> ChangedChecked);

    public record BlankImportPlan(List<SubmissionData> DatasToUpdate, List<SubmissionData> DatasToInsert, int MappedFieldCount,
        List<ChangedCheckedSubmission> ChangedCheckedSubmissions, int UnmatchedRowCount, int SheetRowCount) : IImportPlan
    {
        public List<SubmissionData> ChangedDatas => DatasToUpdate.Concat(DatasToInsert).ToList();

        public int ChangedDataCount => DatasToUpdate.Count + DatasToInsert.Count;

        public int ChangedSubmissionCount => DatasToUpdate.Concat(DatasToInsert).Select(data => data.SubmissionId).Distinct().Count();

        public bool HasChanges => ChangedDataCount > 0;
    }

    public record OverwriteChange(int SubmissionId, string FileName, int DocumentFieldId, string OldData, string NewData);

    public record OverwriteImportPlan(List<SubmissionData> DatasToUpdate, List<SubmissionData> DatasToInsert,
        List<OverwriteChange> Changes, int SkippedCheckedCount, List<ChangedCheckedSubmission> ChangedCheckedSubmissions, int UnmatchedRowCount, int SheetRowCount) : IImportPlan
    {
        public List<SubmissionData> ChangedDatas => DatasToUpdate.Concat(DatasToInsert).ToList();

        public int ChangedDataCount => DatasToUpdate.Count + DatasToInsert.Count;

        public int ChangedSubmissionCount => DatasToUpdate.Concat(DatasToInsert).Select(data => data.SubmissionId).Distinct().Count();

        public bool HasChanges => ChangedDataCount > 0;
    }
}
