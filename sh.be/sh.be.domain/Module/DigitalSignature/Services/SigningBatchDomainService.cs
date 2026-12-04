using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.DigitalSignature.Services
{
    public static class SigningBatchDomainService
    {
        public static void EnsureUploadCount(int fileCount)
        {
            if (fileCount > SigningBatchConst.MAX_FILES_PER_UPLOAD)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTooManyUploadFiles);
            }
        }

        public static string? FindRejectReason(string fileName, long length, long maxLength, HashSet<string> acceptedFileNames)
        {
            if (length <= 0)
            {
                return SigningBatchConst.SKIP_REASON_EMPTY;
            }
            if (!fileName.EndsWith(SigningBatchConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                return SigningBatchConst.SKIP_REASON_NOT_PDF;
            }
            if (length > maxLength)
            {
                return string.Format(SigningBatchConst.SKIP_REASON_TOO_LARGE, maxLength / SigningBatchConst.BYTES_PER_MEGABYTE);
            }
            return acceptedFileNames.Add(fileName) ? null : SigningBatchConst.SKIP_REASON_DUPLICATE;
        }

        public static string BuildBatchObjectKeyPrefix(int signingBatchId)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/";
        }

        public static string BuildSourceObjectKeyPrefix(int signingBatchId)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/{SigningBatchConst.SOURCE_FOLDER}/";
        }

        public static string BuildSourceObjectKey(int signingBatchId, int order)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/{SigningBatchConst.SOURCE_FOLDER}/{order:D6}{SigningBatchConst.PDF_EXTENSION}";
        }

        public static void EnsureSignable(bool hasSignature, bool allowSigningSignedPdf)
        {
            if (hasSignature && !allowSigningSignedPdf)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorPdfAlreadySigned);
            }
        }

        public static string BuildSignedObjectKey(int signingBatchId, int order)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/{SigningBatchConst.SIGNED_FOLDER}/{order:D6}{SigningBatchConst.PDF_EXTENSION}";
        }

        public static string ToErrorMessage(Exception exception)
        {
            var message = exception is UserFriendlyException userFriendlyException
                ? userFriendlyException.Message
                : exception.Message;
            return message.Length > SigningBatchConst.MAX_ERROR_MESSAGE_LENGTH ? message[..SigningBatchConst.MAX_ERROR_MESSAGE_LENGTH] : message;
        }

        // Chứng thư công vụ chỉ cấp cho cán bộ / cơ quan nhà nước: người mở phiên phải xác nhận là chủ chứng thư hoặc được cơ quan ủy quyền
        public static void EnsureOwnerConfirmed(bool isOwnerConfirmed)
        {
            if (!isOwnerConfirmed)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorOwnerNotConfirmed);
            }
        }

        // Phía máy người ký ngừng trả lời (phiên đóng hoặc quá hạn chờ chữ ký) thì cả lô tạm dừng, không đánh lỗi từng file;
        // lỗi riêng của một chữ ký (sai khoá, rác) chỉ làm hỏng đúng file đó
        public static string? ResolveSignPauseReason(int errorCode)
        {
            return errorCode switch
            {
                ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen => SigningBatchConst.PAUSED_BY_SESSION_REASON,
                ErrorCodes.DigitalSignatureErrorSigningRequestTimeout => SigningBatchConst.PAUSED_BY_SIGNATURE_TIMEOUT_REASON,
                _ => null,
            };
        }

        // Gộp văn bản trùng link thành một file ký (đại diện là văn bản có Id nhỏ nhất) và đặt tên file không trùng trong lô.
        // Tên giữ nguyên nếu duy nhất; trùng thì cả nhóm trùng đổi thành "Hộp_Hồ sơ_tên", vẫn trùng thì thêm Id văn bản đứng trước.
        // Tên văn bản thiếu đuôi .pdf được bù đuôi: file trong ZIP cần đuôi để mở được, đóng gói TT05 cũng lấy tên bỏ đuôi làm mã văn bản.
        public static List<ProjectSigningFile> BuildProjectFiles(List<ProjectSigningCandidate> candidates)
        {
            var representatives = candidates
                .GroupBy(candidate => candidate.FileUrl, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.OrderBy(candidate => candidate.SubmissionId).First())
                .Select(candidate => candidate.FileName.EndsWith(SigningBatchConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase)
                    ? candidate
                    : candidate with { FileName = candidate.FileName + SigningBatchConst.PDF_EXTENSION })
                .OrderBy(candidate => candidate.SubmissionId)
                .ToList();

            var duplicatedNames = representatives
                .GroupBy(candidate => candidate.FileName, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            List<(ProjectSigningCandidate Candidate, string Name)> named = [];
            foreach (var candidate in representatives)
            {
                var location = string.Join('_', new[] { candidate.Box, candidate.ProfileRange }
                    .Select(part => new string(part.Where(c => c != '/' && c != '\\' && !char.IsControl(c)).ToArray()).Trim())
                    .Where(part => part.Length > 0));
                named.Add((candidate, duplicatedNames.Contains(candidate.FileName) && location.Length > 0
                    ? string.Format(SigningBatchConst.PROJECT_FILE_NAME_FORMAT, location, candidate.FileName)
                    : candidate.FileName));
            }

            var stillDuplicatedNames = named
                .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            return named
                .Select(item => new ProjectSigningFile(item.Candidate.SubmissionId, item.Candidate.FileUrl,
                    stillDuplicatedNames.Contains(item.Name) ? string.Format(SigningBatchConst.PROJECT_FILE_NAME_FORMAT, item.Candidate.SubmissionId, item.Name) : item.Name))
                .ToList();
        }

        public static IReadOnlyList<string> ResolveSupportedPluginVersions(IReadOnlyList<string> configuredVersions)
        {
            return configuredVersions.Count > 0 ? configuredVersions : PluginConst.DEFAULT_SUPPORTED_VERSIONS;
        }

        public static string? ResolveUnsupportedPluginReason(string version, IReadOnlyList<string> supportedVersions)
        {
            if (version.Length == 0)
            {
                return PluginConst.VERSION_MISSING_REASON;
            }
            return supportedVersions.Any(v => string.Equals(v.Trim(), version, StringComparison.OrdinalIgnoreCase))
                ? null
                : string.Format(PluginConst.VERSION_UNSUPPORTED_REASON, version);
        }
    }

    public record ProjectSigningCandidate(int SubmissionId, string FileName, string FileUrl, string Box, string ProfileRange);

    public record ProjectSigningFile(int SubmissionId, string FileUrl, string FileName);
}
