using sh.be.applications.Module.Ai.Jobs;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Implements;
using sh.be.domain.Module.Ai.Ocr.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Services;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using StackExchange.Redis;

namespace sh.be.tests.Ai
{
    public class AiOcrBatchTests
    {
        private const int FieldA = 11;
        private const int FieldB = 12;
        private const int FieldNotInProject = 99;
        private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0);
        private static readonly Dictionary<int, int> OrderByFieldId = new() { [FieldA] = 1, [FieldB] = 2 };

        private static Submission NewSubmission()
        {
            return Submission.Create(1, 2, "vb.pdf", "", "", "https://kho/vb.pdf", "admin", Now);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("  ", null)]
        [InlineData("overwrite", AiOcrConst.EDITED_MODE_OVERWRITE)]
        [InlineData(" SKIP ", AiOcrConst.EDITED_MODE_SKIP)]
        public void NormalizeEditedMode_accepts_known_modes(string? input, string? expected)
        {
            Assert.Equal(expected, AiOcrBatchDomainService.NormalizeEditedMode(input));
        }

        [Fact]
        public void NormalizeEditedMode_rejects_unknown_mode()
        {
            var exception = Assert.Throws<UserFriendlyException>(() => AiOcrBatchDomainService.NormalizeEditedMode("ALL"));

            Assert.Equal(ErrorCodes.BadRequest, exception.ErrorCode);
        }

        [Fact]
        public void IsEdited_by_status_holder_or_ocr_data()
        {
            var submission = NewSubmission();
            var ocrFieldIds = new HashSet<int> { FieldA };
            var blankOcr = new List<SubmissionData> { submission.CreateData(FieldA, "   ", 1, "", null, Now), submission.CreateData(FieldB, "không OCR", 2, "", null, Now) };
            var filledOcr = new List<SubmissionData> { submission.CreateData(FieldA, "có", 1, "", null, Now) };

            Assert.False(AiOcrBatchDomainService.IsEdited(SubmissionConst.NOT_CHECKED, false, blankOcr, ocrFieldIds));
            Assert.True(AiOcrBatchDomainService.IsEdited(SubmissionConst.NOT_CHECKED, false, filledOcr, ocrFieldIds));
            Assert.True(AiOcrBatchDomainService.IsEdited(SubmissionConst.NOT_CHECKED, true, [], ocrFieldIds));
            Assert.True(AiOcrBatchDomainService.IsEdited(SubmissionConst.CHECKED, false, [], ocrFieldIds));
            Assert.True(AiOcrBatchDomainService.IsEdited(SubmissionConst.RETURNED, false, [], ocrFieldIds));
        }

        [Theory]
        [InlineData(3, 8, 3)]
        [InlineData(3, 1, 1)]
        [InlineData(3, 0, 1)]
        public void ResolveFieldConcurrency_never_exceeds_provider(int service, int provider, int expected)
        {
            Assert.Equal(expected, AiOcrBatchDomainService.ResolveFieldConcurrency(service, provider));
        }

        [Theory]
        [InlineData(5, 3, 3)]
        [InlineData(2, 3, 2)]
        [InlineData(0, 3, 1)]
        public void ResolveSlotCount_is_fields_running_together(int fieldCount, int fieldConcurrency, int expected)
        {
            Assert.Equal(expected, AiOcrBatchDomainService.ResolveSlotCount(fieldCount, fieldConcurrency));
        }

        [Fact]
        public void EstimateTokens_uses_average_or_fields()
        {
            Assert.Equal(4200, AiOcrBatchDomainService.EstimateTokens(4200, 5));
            Assert.Equal(5 * AiOcrConst.ESTIMATED_TOKENS_PER_CALL, AiOcrBatchDomainService.EstimateTokens(null, 5));
            Assert.Equal(5 * AiOcrConst.ESTIMATED_TOKENS_PER_CALL, AiOcrBatchDomainService.EstimateTokens(0, 5));
        }

        [Fact]
        public void BuildWritePlan_overwrites_creates_and_keeps_old_when_empty()
        {
            var submission = NewSubmission();
            var existing = new List<SubmissionData> { submission.CreateData(FieldA, "cũ", 1, "", null, Now) };
            var values = new Dictionary<int, string> { [FieldA] = "mới", [FieldB] = "thêm", [FieldNotInProject] = "bỏ" };

            var plan = AiOcrBatchDomainService.BuildWritePlan(submission, values, existing, OrderByFieldId, "admin", Now);

            Assert.Equal("mới", existing[0].Data);
            var inserted = Assert.Single(plan.DatasToInsert);
            Assert.Equal(FieldB, inserted.DocumentFieldId);
            Assert.Equal("thêm", inserted.Data);
            Assert.Equal(2, plan.Changes.Count);
            var overwritten = Assert.Single(plan.OverwrittenChanges);
            Assert.Equal(("cũ", "mới"), (overwritten.OldData, overwritten.NewData));
            Assert.Equal(SubmissionConst.NOT_CHECKED, submission.StatusCheck);
        }

        [Fact]
        public void BuildWritePlan_too_long_value_keeps_old_and_does_not_throw()
        {
            var submission = NewSubmission();
            var existing = new List<SubmissionData> { submission.CreateData(FieldA, "cũ", 1, "", null, Now) };
            var tooLong = new string('a', SubmissionConst.FIELD_DATA_MAX_LENGTH + 1);
            var values = new Dictionary<int, string> { [FieldA] = tooLong, [FieldB] = tooLong };

            var plan = AiOcrBatchDomainService.BuildWritePlan(submission, values, existing, OrderByFieldId, "admin", Now);

            Assert.Equal("cũ", existing[0].Data);
            Assert.Empty(plan.DatasToInsert);
            Assert.Empty(plan.Changes);
        }

        [Fact]
        public void BuildWritePlan_empty_or_same_value_changes_nothing()
        {
            var submission = NewSubmission();
            var existing = new List<SubmissionData> { submission.CreateData(FieldA, "giữ", 1, "", null, Now) };
            var values = new Dictionary<int, string> { [FieldA] = " giữ ", [FieldB] = "  " };

            var plan = AiOcrBatchDomainService.BuildWritePlan(submission, values, existing, OrderByFieldId, "admin", Now);

            Assert.Equal("giữ", existing[0].Data);
            Assert.Empty(plan.DatasToInsert);
            Assert.Empty(plan.Changes);
        }

        [Fact]
        public void Redis_connection_loss_is_transient()
        {
            var exception = new UserFriendlyException(ErrorCodes.AiErrorOcrCoordinatorUnavailable,
                new RedisConnectionException(ConnectionFailureType.SocketFailure, "mất kết nối", null, CommandStatus.Unknown));

            Assert.True(TransientErrorCodes.IsTransient(exception));
            Assert.True(TransientErrorCodes.IsTransient(new UserFriendlyException(ErrorCodes.AiErrorOcrCoordinatorUnavailable, new TimeoutException())));
            Assert.False(TransientErrorCodes.IsTransient(new UserFriendlyException(ErrorCodes.AiErrorProjectBudgetExhausted)));
        }

        [Theory]
        [InlineData("{\"EditedMode\":\"OVERWRITE\"}", BackgroundTaskConst.TITLE_AI_OCR_MODE_OVERWRITE)]
        [InlineData("{\"EditedMode\":\"SKIP\"}", BackgroundTaskConst.TITLE_AI_OCR_MODE_SKIP)]
        public void BuildTitle_shows_edited_mode(string parametersJson, string modeLabel)
        {
            Assert.Equal(String.Format(BackgroundTaskConst.TITLE_AI_OCR_PROJECT_FORMAT, modeLabel),
                BackgroundTaskDomainService.BuildTitle(BackgroundTaskConst.KIND_AI_OCR_PROJECT, parametersJson));
        }

        [Fact]
        public void BuildTitle_broken_parameters_falls_back_to_kind()
        {
            Assert.Equal(BackgroundTaskConst.KIND_AI_OCR_PROJECT, BackgroundTaskDomainService.BuildTitle(BackgroundTaskConst.KIND_AI_OCR_PROJECT, "{"));
        }

        [Fact]
        public void Finished_notification_goes_to_runner_and_admins_on_failure_only()
        {
            var handler = new AiOcrProjectBackgroundTaskHandler(null!);
            var succeeded = BackgroundTask.Create(BackgroundTaskConst.KIND_AI_OCR_PROJECT, 1, null, "admin", Guid.NewGuid(), 3, "{}", null, Now);
            succeeded.Succeed(null, Now);
            var failed = BackgroundTask.Create(BackgroundTaskConst.KIND_AI_OCR_PROJECT, 1, null, "admin", Guid.NewGuid(), 3, "{}", null, Now);
            failed.Fail("Hết hạn mức", null, Now);

            var succeededRequest = BackgroundTaskService.BuildFinishedNotifyRequest(succeeded, handler);
            var failedRequest = BackgroundTaskService.BuildFinishedNotifyRequest(failed, handler);

            Assert.Equal(NotificationConst.TYPE_AI_OCR_DONE, succeededRequest.Type);
            Assert.False(succeededRequest.IncludeAdmins);
            Assert.Empty(succeededRequest.MemberRoles);
            Assert.Equal(NotificationConst.TYPE_AI_OCR_FAILED, failedRequest.Type);
            Assert.True(failedRequest.IncludeAdmins);
        }

        [Fact]
        public void Notification_text_for_ai_ocr()
        {
            var text = new NotificationTextDto { PairName = "Dự án A", ErrorMessage = "Hết hạn mức" };

            Assert.Equal(NotificationConst.TITLE_AI_OCR_DONE, NotificationTextBuilder.Build(NotificationConst.TYPE_AI_OCR_DONE, true, text).Title);
            var failed = NotificationTextBuilder.Build(NotificationConst.TYPE_AI_OCR_FAILED, true, text);
            Assert.Equal(NotificationConst.TITLE_AI_OCR_FAILED, failed.Title);
            Assert.Contains("Hết hạn mức", failed.Body);
        }
    }
}
