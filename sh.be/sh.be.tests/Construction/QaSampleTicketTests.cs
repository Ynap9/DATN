using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class QaSampleTicketTests
    {
        private static readonly DateTime Now = new(2026, 12, 10, 9, 0, 0);

        [Theory]
        [InlineData(10, 30, 3)]
        [InlineData(11, 30, 4)]
        [InlineData(100, 30, 30)]
        [InlineData(1, 30, 1)]
        [InlineData(5, 100, 5)]
        [InlineData(0, 30, 0)]
        public void CalculateSampleSize_RoundsUpWithinBounds(int documentCount, double samplePercent, int expected)
        {
            Assert.Equal(expected, QaSamplingDomainService.CalculateSampleSize(documentCount, (decimal)samplePercent));
        }

        [Theory]
        [InlineData(3, 50, 2)]
        [InlineData(7, 50, 4)]
        [InlineData(30, 50, 15)]
        [InlineData(1, 1, 1)]
        public void CalculateFailThreshold_RoundsUpMinimumOne(int sampleSize, double thresholdPercent, int expected)
        {
            Assert.Equal(expected, QaSamplingDomainService.CalculateFailThreshold(sampleSize, (decimal)thresholdPercent));
        }

        [Fact]
        public void SelectSimpleRandom_IsStableBySeedAndIgnoresInputOrder()
        {
            var ids = Enumerable.Range(1, 50).ToList();
            var shuffled = ids.OrderByDescending(id => id).ToList();

            var first = QaSamplingDomainService.SelectSimpleRandom(ids, 10, 12345);
            var second = QaSamplingDomainService.SelectSimpleRandom(shuffled, 10, 12345);

            Assert.Equal(first, second);
            Assert.Equal(10, first.Distinct().Count());
            Assert.All(first, id => Assert.Contains(id, ids));
            Assert.Equal(first.Order().ToList(), first);
        }

        [Fact]
        public void SelectSimpleRandom_TakesAllWhenSampleCoversList()
        {
            Assert.Equal([1, 2, 3], QaSamplingDomainService.SelectSimpleRandom([3, 1, 2, 2], 5, 1));
        }

        private static QaTicket ActiveTicket(int documentCount, int sampleSize, int failThreshold)
        {
            var ticket = QaTicket.CreateSampleWaiting(1, 1, "qa1", 9, documentCount, "leader", Now);
            ticket.StartRound(documentCount, sampleSize, failThreshold - 1, 30, 50, QaAssignmentConst.DEFAULT_STRATEGY, 1, true, "qa1", Now);
            return ticket;
        }

        [Fact]
        public void Evaluate_ReturnsNullUntilEverySampleReviewed()
        {
            var ticket = ActiveTicket(10, 3, 2);
            ticket.RecordFirstReviews(2, 1, "qa1", Now);

            Assert.Null(ticket.Evaluate());
        }

        [Fact]
        public void Evaluate_PassesWhenFailuresBelowThreshold()
        {
            var ticket = ActiveTicket(10, 3, 2);
            ticket.RecordFirstReviews(3, 1, "qa1", Now);

            Assert.Equal(QaAssignmentConst.TICKET_STATUS_PASSED, ticket.Evaluate());
        }

        [Fact]
        public void Evaluate_StopsEarlyWhenFailuresReachThreshold()
        {
            var ticket = ActiveTicket(10, 3, 2);
            ticket.RecordFirstReviews(2, 2, "qa1", Now);

            Assert.Equal(QaAssignmentConst.TICKET_STATUS_REJECTED, ticket.Evaluate());
        }

        [Theory]
        [InlineData(14, QaAssignmentConst.TICKET_STATUS_PASSED)]
        [InlineData(15, QaAssignmentConst.TICKET_STATUS_REJECTED)]
        public void Evaluate_EqualThresholdRejects(int failedCount, string expected)
        {
            var ticket = ActiveTicket(100, 30, 15);
            ticket.RecordFirstReviews(30, failedCount, "qa1", Now);

            Assert.Equal(expected, ticket.Evaluate());
        }

        [Fact]
        public void StartRound_OnlyFromWaitingOrRejected()
        {
            var ticket = ActiveTicket(10, 3, 2);

            var exception = Assert.Throws<UserFriendlyException>(() =>
                ticket.StartRound(10, 3, 1, 30, 50, QaAssignmentConst.DEFAULT_STRATEGY, 2, true, "qa1", Now));
            Assert.Equal(ErrorCodes.ConstructionErrorQaTicketStatusInvalid, exception.ErrorCode);

            ticket.RecordFirstReviews(2, 2, "qa1", Now);
            ticket.Reject("qa1", Now);
            ticket.StartRound(8, 3, 1, 30, 50, QaAssignmentConst.DEFAULT_STRATEGY, 2, true, "d1", Now.AddHours(1));

            Assert.Equal(2, ticket.Round);
            Assert.Equal(1, ticket.RejectedCount);
            Assert.Equal(0, ticket.ReviewedCount);
            Assert.Equal(0, ticket.FailedCount);
            Assert.Equal(QaAssignmentConst.TICKET_STATUS_ACTIVE, ticket.Status);
        }

        [Fact]
        public void ChangeWaitingQa_SwitchesOnlyWaitingTicket()
        {
            var ticket = QaTicket.CreateSampleWaiting(1, 1, "qa1", 9, 10, "leader", Now);

            Assert.False(ticket.ChangeWaitingQa("qa1", "leader", Now));
            Assert.True(ticket.ChangeWaitingQa("qa2", "leader", Now));
            Assert.Equal("qa2", ticket.QaUserId);

            ticket.StartRound(10, 3, 1, 30, 50, QaAssignmentConst.DEFAULT_STRATEGY, 1, true, "qa2", Now);
            Assert.Throws<UserFriendlyException>(() => ticket.ChangeWaitingQa("qa3", "leader", Now));
        }
    }
}
