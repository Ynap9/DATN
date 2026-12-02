using System.ComponentModel.DataAnnotations;

namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssignmentRequestDto
    {
        [Required]
        public string Role { get; set; } = String.Empty;
        [Required]
        public string Unit { get; set; } = String.Empty;
        [Required]
        public string Mode { get; set; } = String.Empty;
        [Required]
        [MinLength(1)]
        public List<BulkAssigneeDto> Assignees { get; set; } = new();
        public string? PreviewToken { get; set; }
    }
}
