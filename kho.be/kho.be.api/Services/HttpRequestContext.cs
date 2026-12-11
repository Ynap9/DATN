using kho.be.applications.Base.Interfaces.Api;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.api.Services
{
    public class HttpRequestContext : IRequestContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpRequestContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string? UserId
        {
            get
            {
                var user = _httpContextAccessor.HttpContext?.User;
                return user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue(Claims.Subject);
            }
        }

        public string? Source
        {
            get
            {
                var request = _httpContextAccessor.HttpContext?.Request;
                return request == null ? null : $"{request.Method} {request.Path}";
            }
        }

        public string? ContentType => _httpContextAccessor.HttpContext?.Request.ContentType;
    }
}
