using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Ai.Budgets.Entities
{
    // Hạn mức token cộng dồn của một dự án; không có dòng hoặc TokenLimit null là không giới hạn
    [Table(nameof(ProjectAiBudget), Schema = DbSchemas.Ai)]
    [Index(nameof(ProjectId), IsUnique = true, Name = $"IX_{nameof(ProjectAiBudget)}_{nameof(ProjectId)}")]
    public class ProjectAiBudget
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProjectId { get; private set; }
        public long? TokenLimit { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }

        private ProjectAiBudget()
        {
        }

        public static ProjectAiBudget Create(int projectId, long? tokenLimit, string? createdBy, DateTime createdDate)
        {
            var budget = new ProjectAiBudget
            {
                ProjectId = projectId,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
            budget.SetTokenLimit(tokenLimit);
            return budget;
        }

        public void Update(long? tokenLimit, string? modifiedBy, DateTime modifiedDate)
        {
            SetTokenLimit(tokenLimit);
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        private void SetTokenLimit(long? tokenLimit)
        {
            if (tokenLimit < 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Hạn mức token không được âm");
            }
            TokenLimit = tokenLimit;
        }
    }
}
