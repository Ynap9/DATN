namespace kho.be.shared.Interfaces
{
    // Trường audit + xoá mềm chung của entity kho; KhoDbContext tự điền khi lưu và lọc dòng Deleted
    public interface ISoftDelted
    {
        string? CreatedBy { get; set; }
        DateTime? CreatedDate { get; set; }
        bool Deleted { get; set; }
        DateTime? DeletedDate { get; set; }
        string? DeletedBy { get; set; }
    }
}
