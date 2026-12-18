using kho.be.domain.Module.Archive.Entities;
using kho.be.shared.Constants.Archive;
using System.Globalization;

namespace kho.be.applications.Module.Archive.Implements
{
    public static class ArchiveDossierValues
    {
        // Giá trị 18 thẻ hồ sơ theo DB, định dạng như EAD: ngày dd/MM/yyyy, số nguyên, 0-1
        public static Dictionary<string, string> Build(ArchiveDossier dossier)
        {
            return new Dictionary<string, string>
            {
                [ArchiveConst.ELEMENT_TITLE] = dossier.Title,
                [ArchiveConst.ELEMENT_MAINTENANCE] = dossier.Maintenance,
                [ArchiveConst.ELEMENT_MODE] = dossier.Mode,
                [ArchiveConst.ELEMENT_LANGUAGE] = dossier.Language,
                [ArchiveConst.ELEMENT_START_DATE] = dossier.StartDate?.ToString(ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty,
                [ArchiveConst.ELEMENT_END_DATE] = dossier.EndDate?.ToString(ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty,
                [ArchiveConst.ELEMENT_KEYWORD] = dossier.Keyword ?? String.Empty,
                [ArchiveConst.ELEMENT_TOTAL_DOC] = dossier.TotalDoc.ToString(CultureInfo.InvariantCulture),
                [ArchiveConst.ELEMENT_NUMBER_OF_PAPER] = dossier.NumberOfPaper?.ToString(CultureInfo.InvariantCulture) ?? String.Empty,
                [ArchiveConst.ELEMENT_NUMBER_OF_PAGE] = dossier.NumberOfPage.ToString(CultureInfo.InvariantCulture),
                [ArchiveConst.ELEMENT_FORMAT] = dossier.Format ?? String.Empty,
                [ArchiveConst.ELEMENT_INFOR_SIGN] = dossier.InforSign ?? String.Empty,
                [ArchiveConst.ELEMENT_CONFIDENCE_LEVEL] = dossier.ConfidenceLevel ?? String.Empty,
                [ArchiveConst.ELEMENT_PAPER_FILE_CODE] = dossier.PaperFileCode ?? String.Empty,
                [ArchiveConst.ELEMENT_DESCRIPTION] = dossier.Description ?? String.Empty,
                [ArchiveConst.ELEMENT_RISK_RECOVERY] = dossier.RiskRecovery ? ArchiveConst.BOOLEAN_TRUE : ArchiveConst.BOOLEAN_FALSE,
                [ArchiveConst.ELEMENT_RISK_RECOVERY_STATUS] = dossier.RiskRecoveryStatus ?? String.Empty,
            };
        }
    }
}
