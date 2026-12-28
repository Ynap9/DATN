using Microsoft.Extensions.Logging.Abstractions;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Packaging;

namespace kho.be.tests.Packaging
{
    public class PackageFieldValidationTests
    {
        private const string PACKAGE_CODE = "H49.24.2020.10";

        private static readonly Dictionary<string, HashSet<string>> Codes = new() { ["LANGUAGE"] = ["01", "02"] };

        private static PackageFieldValidationResult Validate(int packageType, PackageSchemaField field, params (string Element, string Value)[] values)
        {
            var service = new PackageConfigService(null!, null!, NullLogger<PackageConfigService>.Instance, null!, TimeProvider.System, null!);
            return service.ValidateFields(packageType, [field], element => values.FirstOrDefault(v => v.Element == element).Value ?? String.Empty, Codes, PACKAGE_CODE);
        }

        private static PackageSchemaField Field(string elementName, Action<PackageSchemaField>? configure = null)
        {
            var field = new PackageSchemaField { ElementName = elementName, DisplayName = elementName };
            configure?.Invoke(field);
            return field;
        }

        [Fact]
        public void RequiredFieldMustHaveValue()
        {
            var field = Field("confidenceLevel", f => f.Requirement = PackageSchemaFieldConst.REQUIRED);

            Assert.Contains("confidenceLevel", Assert.Single(Validate(PackageConst.SIP_HOSO, field).Errors));
            Assert.Empty(Validate(PackageConst.SIP_HOSO, field, ("confidenceLevel", "02")).Errors);
        }

        [Theory]
        [InlineData("02", 1)]
        [InlineData("03", 1)]
        [InlineData("01", 0)]
        public void ConditionalFieldIsRequiredOnlyWhenConditionMatches(string mode, int errorCount)
        {
            var field = Field("description", f =>
            {
                f.Requirement = PackageSchemaFieldConst.CONDITIONAL;
                f.ConditionElement = "mode";
                f.ConditionValues = "02, 03";
            });

            Assert.Equal(errorCount, Validate(PackageConst.SIP_HOSO, field, ("mode", mode)).Errors.Count);
        }

        [Theory]
        [InlineData("12345", 0)]
        [InlineData("123456", 1)]
        public void ValueLongerThanMaxLengthIsRejected(string value, int errorCount)
        {
            Assert.Equal(errorCount, Validate(PackageConst.SIP_HOSO, Field("codeNumber", f => f.MaxLength = 5), ("codeNumber", value)).Errors.Count);
        }

        [Theory]
        [InlineData("7", 0)]
        [InlineData("-7", 1)]
        [InlineData("7,5", 1)]
        [InlineData("٧", 1)]
        public void NumberFieldAcceptsAsciiDigitsOnly(string value, int errorCount)
        {
            var field = Field("numberOfPage", f => f.DataType = PackageSchemaFieldConst.DATA_TYPE_NUMBER);

            Assert.Equal(errorCount, Validate(PackageConst.SIP_HOSO, field, ("numberOfPage", value)).Errors.Count);
        }

        [Theory]
        [InlineData(PackageConst.AIP_HOSO, "2020", 0)]
        [InlineData(PackageConst.AIP_HOSO, "11/2020", 0)]
        [InlineData(PackageConst.SIP_HOSO, "2020", 1)]
        [InlineData(PackageConst.SIP_HOSO, "09/11/2020", 0)]
        [InlineData(PackageConst.SIP_HOSO, "31/02/2020", 1)]
        public void ShortDateIsAllowedInAipOnly(int packageType, string value, int errorCount)
        {
            var field = Field("startDate", f => f.DataType = PackageSchemaFieldConst.DATA_TYPE_DATE);

            Assert.Equal(errorCount, Validate(packageType, field, ("startDate", value)).Errors.Count);
        }

        [Theory]
        [InlineData("01, 02", true, 0)]
        [InlineData("01, 99", true, 1)]
        [InlineData("01, 02", false, 1)]
        public void CodeMustBeInCatalog(string value, bool allowMultiple, int errorCount)
        {
            var field = Field("language", f =>
            {
                f.CodeGroup = "LANGUAGE";
                f.AllowMultipleValues = allowMultiple;
            });

            Assert.Equal(errorCount, Validate(PackageConst.SIP_HOSO, field, ("language", value)).Errors.Count);
        }

        // Mã văn bản lệch chỉ cảnh báo, không chặn nhận gói
        [Fact]
        public void DocCodeOutsidePackageCodeIsWarningOnly()
        {
            var ordinal = "1".PadLeft(PackageSessionConst.DOC_ORDINAL_LENGTH, '0');
            var field = Field(PackageSessionConst.DOC_CODE);

            var valid = Validate(PackageConst.SIP_HOSO, field, (PackageSessionConst.DOC_CODE, $"{PACKAGE_CODE}.{ordinal}"));
            Assert.Empty(valid.Messages);

            var otherDossier = Validate(PackageConst.SIP_HOSO, field, (PackageSessionConst.DOC_CODE, $"H49.24.2020x10.{ordinal}"));
            Assert.Empty(otherDossier.Errors);
            Assert.Single(otherDossier.Warnings);
        }
    }
}
