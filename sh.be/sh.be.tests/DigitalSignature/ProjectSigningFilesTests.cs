using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.infrastructure.external.Storage.Implements;
using sh.be.shared.Settings;

namespace sh.be.tests.DigitalSignature
{
    public class ProjectSigningFilesTests
    {
        private static ProjectSigningCandidate Candidate(int id, string fileName, string url, string box = "", string profile = "")
        {
            return new ProjectSigningCandidate(id, fileName, url, box, profile);
        }

        [Fact]
        public void BuildProjectFiles_MergesDocumentsSharingALinkIntoOneFileRepresentedByLowestId()
        {
            var files = SigningBatchDomainService.BuildProjectFiles(
            [
                Candidate(7, "b.pdf", "https://kho/datn/pdf/b.pdf"),
                Candidate(3, "a.pdf", "https://kho/datn/pdf/shared.pdf"),
                Candidate(5, "a-copy.pdf", "https://KHO/datn/pdf/SHARED.pdf"),
            ]);

            Assert.Equal([3, 7], files.Select(file => file.SubmissionId).ToArray());
            Assert.Equal("a.pdf", files[0].FileName);
        }

        [Fact]
        public void BuildProjectFiles_KeepsUniqueNamesUnchanged()
        {
            var files = SigningBatchDomainService.BuildProjectFiles(
            [
                Candidate(1, "a.pdf", "u1", "H01", "HS-1"),
                Candidate(2, "b.pdf", "u2", "H01", "HS-1"),
            ]);

            Assert.Equal(["a.pdf", "b.pdf"], files.Select(file => file.FileName).ToArray());
        }

        [Fact]
        public void BuildProjectFiles_AppendsPdfExtensionBeforeCheckingDuplicates()
        {
            var files = SigningBatchDomainService.BuildProjectFiles(
            [
                Candidate(1, "H05.0000001", "u1", "H01", "HS-1"),
                Candidate(2, "b", "u2", "H01", "HS-1"),
                Candidate(3, "b.PDF", "u3", "H02", "HS-2"),
            ]);

            Assert.Equal(["H05.0000001.pdf", "H01_HS-1_b.pdf", "H02_HS-2_b.PDF"], files.Select(file => file.FileName).ToArray());
        }

        [Fact]
        public void BuildProjectFiles_PrefixesBoxAndProfileToEveryFileOfADuplicatedName()
        {
            var files = SigningBatchDomainService.BuildProjectFiles(
            [
                Candidate(1, "a.pdf", "u1", "H01", "HS-1"),
                Candidate(2, "A.PDF", "u2", "H02", "HS-9"),
                Candidate(3, "c.pdf", "u3", "H01", "HS-1"),
            ]);

            Assert.Equal(["H01_HS-1_a.pdf", "H02_HS-9_A.PDF", "c.pdf"], files.Select(file => file.FileName).ToArray());
        }

        [Fact]
        public void BuildProjectFiles_AddsSubmissionIdWhenPrefixedNamesStillCollideOrLocationIsEmpty()
        {
            var files = SigningBatchDomainService.BuildProjectFiles(
            [
                Candidate(1, "a.pdf", "u1"),
                Candidate(2, "a.pdf", "u2"),
                Candidate(3, "d.pdf", "u3", "H01", "HS-1"),
                Candidate(4, "d.pdf", "u4", "H01", "HS-1"),
            ]);

            Assert.Equal(["1_a.pdf", "2_a.pdf", "3_H01_HS-1_d.pdf", "4_H01_HS-1_d.pdf"], files.Select(file => file.FileName).ToArray());
        }

        [Fact]
        public void BuildProjectFiles_RemovesPathSeparatorsFromBoxAndProfile()
        {
            var files = SigningBatchDomainService.BuildProjectFiles(
            [
                Candidate(1, "a.pdf", "u1", "H/01", "HS\\1"),
                Candidate(2, "a.pdf", "u2", "H02", ""),
            ]);

            Assert.Equal(["H01_HS1_a.pdf", "H02_a.pdf"], files.Select(file => file.FileName).ToArray());
        }

        [Fact]
        public void BuildProjectFiles_ReturnsNothingWithoutCandidates()
        {
            Assert.Empty(SigningBatchDomainService.BuildProjectFiles([]));
        }

        private static S3FileStorageExternal Storage(string url, string bucket)
        {
            return new S3FileStorageExternal(Options.Create(new S3Settings { Url = url, Bucket = bucket }), NullLogger<S3FileStorageExternal>.Instance);
        }

        [Theory]
        [InlineData("https://minio-api.yna.io.vn/datn/pdf/114.21.pdf", "pdf/114.21.pdf")]
        [InlineData("https://MINIO-API.yna.io.vn/datn/pdf/a%20b.pdf", "pdf/a b.pdf")]
        public void TryGetObjectKey_ReturnsKeyOfLinkInConfiguredBucket(string fileUrl, string expected)
        {
            Assert.Equal(expected, Storage("https://minio-api.yna.io.vn/", "datn").TryGetObjectKey(fileUrl));
        }

        [Theory]
        [InlineData("https://example.com/zz59.pdf")]
        [InlineData("https://minio-api.yna.io.vn/khac/pdf/a.pdf")]
        [InlineData("https://other-host/datn/pdf/a.pdf")]
        [InlineData("https://minio-api.yna.io.vn/datn/pdf/a.pdf?X-Amz-Signature=abc")]
        [InlineData("https://minio-api.yna.io.vn/datn/")]
        public void TryGetObjectKey_ReturnsNullForOtherStorageQueryOrEmptyKey(string fileUrl)
        {
            Assert.Null(Storage("https://minio-api.yna.io.vn", "datn").TryGetObjectKey(fileUrl));
        }
    }
}
