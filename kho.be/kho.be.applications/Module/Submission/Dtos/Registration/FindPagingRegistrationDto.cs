using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Bộ lọc danh sách đăng ký nộp; Keyword tìm trong mã yêu cầu, tóm tắt nội dung, tên phông, tên phông đề nghị, tên cơ quan
    public class FindPagingRegistrationDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        // Chỉ viên chức dùng; cơ quan nộp luôn chỉ thấy cơ quan mình
        [FromQuery(Name = "agencyId")]
        public int? AgencyId { get; set; }
        // Năm của mã yêu cầu; Nháp chưa có mã thì theo năm lập
        [FromQuery(Name = "year")]
        public int? Year { get; set; }
    }
}
