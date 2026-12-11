namespace sh.be.applications.Module.Construction.Dtos.Project
{
    // Xem trước giải phóng kho, đếm theo link (nhiều văn bản cùng link là 1 file)
    public class ViewProjectStorageReleasePreviewDto
    {
        // Văn bản đã có bản ký, chưa xoá mềm
        public int SignedDocuments { get; set; }
        // Số file gốc sẽ xoá
        public int ReleasableFiles { get; set; }
        public int AlreadyReleasedFiles { get; set; }
        // Văn bản đã ký có link ngoài kho, bỏ qua
        public int ExternalLinkDocuments { get; set; }
        // File còn văn bản chưa ký cùng link, bỏ qua
        public int SharedFiles { get; set; }
        // Văn bản chưa ký, giữ nguyên
        public int UnsignedDocuments { get; set; }
        public int? RunningBackgroundTaskId { get; set; }
    }

    public class StartProjectStorageReleaseDto
    {
        public Guid RequestId { get; set; }
    }

    public class ViewStartProjectStorageReleaseDto
    {
        public int BackgroundTaskId { get; set; }
    }

    public class ProjectStorageReleaseParametersDto
    {
        public int ProjectId { get; set; }
    }

    // Kết quả tác vụ giải phóng kho (ResultJson), đếm theo link
    public class ProjectStorageReleaseResultDto
    {
        public int ReleasedFiles { get; set; }
        public long ReleasedBytes { get; set; }
        public int SkippedExternal { get; set; }
        public int SkippedShared { get; set; }
        public int SkippedUnsigned { get; set; }
    }
}
