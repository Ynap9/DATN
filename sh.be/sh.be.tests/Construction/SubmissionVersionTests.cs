using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class SubmissionVersionTests
    {
        private static readonly DateTime Created = new(2026, 12, 1, 8, 0, 0);
        private static readonly DateTime Later = Created.AddHours(1);
        private static readonly DateTime Latest = Created.AddHours(2);

        private static Submission NewSubmission()
        {
            return Submission.Create(1, 2, "vb.pdf", "", "", "https://kho/vb.pdf", "admin", Created);
        }

        private static SubmissionData NewData(Submission submission, int fieldId, DateTime createdDate)
        {
            return submission.CreateData(fieldId, "giá trị", 1, "", "admin", createdDate);
        }

        [Fact]
        public void GetVersionDate_AllDatesAreNull_FallsBackToSubmissionCreatedDate()
        {
            Assert.Equal(Created, SubmissionDomainService.GetVersionDate(null, Created, []));
        }

        [Fact]
        public void GetVersionDate_NewImportedSubmission_UsesLatestDataCreatedDate()
        {
            var submission = NewSubmission();
            var datas = new List<SubmissionData> { NewData(submission, 1, Created), NewData(submission, 2, Later) };

            Assert.Equal(Later, SubmissionDomainService.GetVersionDate(submission, datas));
        }

        [Fact]
        public void GetVersionDate_SubmissionCheckedLaterThanData_UsesSubmissionModifiedDate()
        {
            var submission = NewSubmission();
            var datas = new List<SubmissionData> { NewData(submission, 1, Created) };
            submission.Check("admin", "admin", null, [], Latest, false);

            Assert.Equal(Latest, SubmissionDomainService.GetVersionDate(submission, datas));
        }

        [Fact]
        public void GetVersionDate_DataModifiedLaterThanSubmission_UsesDataModifiedDate()
        {
            var submission = NewSubmission();
            var data = NewData(submission, 1, Created);
            submission.Check("admin", "admin", null, [], Later, false);
            data.Overwrite("giá trị mới", "admin", Latest);

            Assert.Equal(Latest, SubmissionDomainService.GetVersionDate(submission, [data]));
        }

        [Fact]
        public void GetVersionDate_IgnoresDeletedData()
        {
            var submission = NewSubmission();
            var kept = NewData(submission, 1, Created);
            var deleted = NewData(submission, 2, Latest);
            deleted.Delete("admin", Latest);

            Assert.Equal(Created, SubmissionDomainService.GetVersionDate(submission, [kept, deleted]));
        }

        [Fact]
        public void EnsureVersionUnchanged_SameDate_Passes()
        {
            var submission = NewSubmission();
            var datas = new List<SubmissionData> { NewData(submission, 1, Later) };

            SubmissionDomainService.EnsureVersionUnchanged(submission, datas, Later);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public void EnsureVersionUnchanged_DateOffByOneTick_ThrowsChanged(long tickOffset)
        {
            var submission = NewSubmission();
            var datas = new List<SubmissionData> { NewData(submission, 1, Later) };

            var exception = Assert.Throws<UserFriendlyException>(() =>
                SubmissionDomainService.EnsureVersionUnchanged(submission, datas, Later.AddTicks(tickOffset)));

            Assert.Equal(ErrorCodes.ConstructionErrorSubmissionChanged, exception.ErrorCode);
        }

        [Fact]
        public void EnsureVersionUnchanged_MissingDate_ThrowsChanged()
        {
            var submission = NewSubmission();

            Assert.Throws<UserFriendlyException>(() => SubmissionDomainService.EnsureVersionUnchanged(submission, [], null));
        }
    }
}
