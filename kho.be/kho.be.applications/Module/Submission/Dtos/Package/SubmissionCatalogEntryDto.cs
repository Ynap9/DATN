namespace kho.be.applications.Module.Submission.Dtos.Package
{
    // Dòng mục lục dùng khi đối chiếu gói nộp
    public record SubmissionCatalogEntryDto(string Code, int OrderNo, string? AccessMode, int? PageCount);
}
