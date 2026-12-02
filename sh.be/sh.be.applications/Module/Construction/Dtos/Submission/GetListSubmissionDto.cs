namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class GetListSubmissionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
        public string FileUrlS3Object { get; set; } = String.Empty;
        public string ProfileRange { get; set; } = String.Empty;
        public string Box { get; set; } = String.Empty;
        public int StatusCheck { get; set; }
        public int StatusQa { get; set; }
        public string? QaReason { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        // Có bản ký thì SignedDate có giá trị; xem bản ký qua GET {id}/signed-url
        public DateTime? SignedDate { get; set; }
        public int? SigningBatchId { get; set; }
        public string? HolderUserName { get; set; }
        // Số lần bị trả với người nhập đang giữ; null khi không ai giữ
        public int? ReturnCount { get; set; }
        public bool IsInPool { get; set; }
        public List<SubmissionDataDto> SubmissionDatas { get; set; } = new();
    }
}
