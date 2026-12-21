using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    public class SaveCatalogItemDto
    {
        public string? Code { get; set; }
        public string? Title { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? PageCount { get; set; }
        public string? AccessMode { get; set; }
        public string? Source { get; set; }
        public int? DocumentCount { get; set; }
        public string? Note { get; set; }
    }
}
