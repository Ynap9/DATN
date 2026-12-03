using System.Text.Json;

namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    // Tham số tác vụ nền SUBMISSION_IMPORT (ParametersJson)
    public class SubmissionImportParametersDto
    {
        public string Source { get; set; } = String.Empty;
        public string Mode { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
        // DTO import route gửi lên, kiểu theo Source + Mode
        public JsonElement Request { get; set; }
    }
}
