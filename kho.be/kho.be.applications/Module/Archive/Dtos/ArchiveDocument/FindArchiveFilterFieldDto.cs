using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDocument
{
    public class FindArchiveFilterFieldDto
    {
        [FromQuery(Name = "documentTypeId")]
        public int? DocumentTypeId { get; set; }
    }

}
