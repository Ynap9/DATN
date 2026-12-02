using System.ComponentModel.DataAnnotations;

namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class FindBulkAssignmentSummaryDto
    {
        [Required]
        public string Role { get; set; } = String.Empty;
    }
}
