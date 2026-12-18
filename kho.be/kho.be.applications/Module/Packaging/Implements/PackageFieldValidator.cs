using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Packaging;
using System.Globalization;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Packaging.Implements
{
    // Một nguồn luật kiểm giá trị theo cấu hình đóng gói, dùng chung cho đóng gói, nạp gói vào kho và sửa đặc tả văn bản
    public static class PackageFieldValidator
    {
        // Ô trống: lỗi khi trường bắt buộc, hoặc bắt buộc theo điều kiện mà ô điều kiện mang một trong các giá trị điều kiện;
        // ô có giá trị: kiểm độ dài, kiểu số / 0-1 / ngày, mã danh mục. Dạng mã văn bản của SIP là cảnh báo: đóng gói coi là lỗi, kho chỉ cảnh báo
        public static PackageFieldValidationResult Validate(int packageType, IEnumerable<PackageSchemaField> fields, Func<string, string> getValue,
            Dictionary<string, HashSet<string>> codesByGroup, string? packageCode)
        {
            var result = new PackageFieldValidationResult();
            foreach (var field in fields)
            {
                var label = String.Format(PackageSessionConst.FIELD_LABEL_FORMAT, field.DisplayName, field.ElementName);
                var value = getValue(field.ElementName);
                if (value.Length == 0)
                {
                    var isRequired = field.Requirement == PackageSchemaFieldConst.REQUIRED
                        || (field.Requirement == PackageSchemaFieldConst.CONDITIONAL
                            && field.ConditionElement != null
                            && (field.ConditionValues ?? String.Empty).Split(',', StringSplitOptions.TrimEntries)
                                .Contains(getValue(field.ConditionElement)));
                    if (isRequired)
                    {
                        result.AddError(String.Format(PackageSessionConst.FIELD_REQUIRED_FORMAT, label));
                    }
                    continue;
                }

                if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
                {
                    result.AddError(String.Format(PackageSessionConst.FIELD_TOO_LONG_FORMAT, label, field.MaxLength));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER && !value.All(char.IsAsciiDigit))
                {
                    result.AddError(String.Format(PackageSessionConst.FIELD_NOT_NUMBER_FORMAT, label, value));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_BOOLEAN && value != "1" && value != "0")
                {
                    result.AddError(String.Format(PackageSessionConst.FIELD_NOT_BOOLEAN_FORMAT, label, value));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_DATE)
                {
                    var formats = GetDateFormats(packageType, field.ElementName);
                    if (!DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    {
                        result.AddError(String.Format(PackageSessionConst.FIELD_DATE_INVALID_FORMAT, label, string.Join(", ", formats), value));
                    }
                }
                if (field.CodeGroup != null)
                {
                    var codes = codesByGroup.GetValueOrDefault(field.CodeGroup) ?? new HashSet<string>();
                    var values = field.AllowMultipleValues ? value.Split(',', StringSplitOptions.TrimEntries) : new[] { value };
                    var invalidValues = values.Where(v => !codes.Contains(v)).ToList();
                    if (invalidValues.Count > 0)
                    {
                        result.AddError(String.Format(PackageSessionConst.FIELD_CODE_INVALID_FORMAT, label, string.Join(",", invalidValues)));
                    }
                }
                if (field.ElementName == PackageSessionConst.DOC_CODE && packageType == PackageConst.SIP_HOSO
                    && !Regex.IsMatch(value, $"^{Regex.Escape(packageCode ?? String.Empty)}\\.[0-9]{{{PackageSessionConst.DOC_ORDINAL_LENGTH}}}$"))
                {
                    result.AddWarning(String.Format(PackageSessionConst.SIP_HOSO_DOC_CODE_INVALID_FORMAT, label, packageCode, PackageSessionConst.DOC_ORDINAL_LENGTH, value));
                }
                if (field.ElementName == PackageSessionConst.DOC_CODE && packageType == PackageConst.SIP_TAILIEU
                    && !Regex.IsMatch(value, $"\\.[0-9]{{{PackageSessionConst.DOC_ORDINAL_LENGTH}}}$"))
                {
                    result.AddWarning(String.Format(PackageSessionConst.SIP_TAILIEU_DOC_CODE_INVALID_FORMAT, label, PackageSessionConst.DOC_ORDINAL_LENGTH, value));
                }
            }
            return result;
        }

        // Dạng ngày nhận được của một thẻ: AIP cho ngày rút gọn (MM/yyyy, yyyy) ở thời gian bắt đầu / kết thúc / ngày văn bản, còn lại dd/MM/yyyy
        public static string[] GetDateFormats(int packageType, string elementName)
        {
            var isShortDateAllowed = PackageSessionConst.SHORT_DATE_PACKAGE_TYPES.Contains(packageType)
                && PackageSessionConst.SHORT_DATE_ELEMENTS.Contains(elementName);
            return isShortDateAllowed ? PackageSessionConst.SHORT_DATE_FORMATS : PackageSessionConst.FULL_DATE_FORMATS;
        }
    }
}
