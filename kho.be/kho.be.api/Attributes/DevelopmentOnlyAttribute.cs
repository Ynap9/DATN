namespace kho.be.api.Attributes
{
    // Đánh dấu action chỉ có khi chạy Development; môi trường khác DevelopmentOnlyConvention gỡ hẳn action nên route không tồn tại
    [AttributeUsage(AttributeTargets.Method)]
    public class DevelopmentOnlyAttribute : Attribute
    {
    }
}
