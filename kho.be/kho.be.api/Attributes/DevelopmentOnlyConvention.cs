using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace kho.be.api.Attributes
{
    // Gỡ action gắn [DevelopmentOnly] khi không chạy Development
    public class DevelopmentOnlyConvention : IApplicationModelConvention
    {
        private readonly bool _isDevelopment;

        public DevelopmentOnlyConvention(bool isDevelopment)
        {
            _isDevelopment = isDevelopment;
        }

        public void Apply(ApplicationModel application)
        {
            if (_isDevelopment)
            {
                return;
            }
            foreach (var controller in application.Controllers)
            {
                foreach (var action in controller.Actions.Where(a => a.Attributes.OfType<DevelopmentOnlyAttribute>().Any()).ToList())
                {
                    controller.Actions.Remove(action);
                }
            }
        }
    }
}
