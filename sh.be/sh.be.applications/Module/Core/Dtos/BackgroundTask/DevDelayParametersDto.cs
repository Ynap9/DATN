using System.ComponentModel.DataAnnotations;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Core.Dtos.BackgroundTask
{
    // Tham số Kind DEV_DELAY: chạy Seconds giây, FailTimes lần đầu giả lỗi tạm thời
    public class DevDelayParametersDto
    {
        [Range(1, BackgroundTaskConst.DEV_DELAY_MAX_SECONDS)]
        public int Seconds { get; set; }
        [Range(0, int.MaxValue)]
        public int FailTimes { get; set; }
    }
}
