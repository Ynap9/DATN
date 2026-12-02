using System.ComponentModel.DataAnnotations;

namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssigneeDto
    {
        [Required]
        public string UserId { get; set; } = String.Empty;
        public int? Quantity { get; set; }
    }
}
