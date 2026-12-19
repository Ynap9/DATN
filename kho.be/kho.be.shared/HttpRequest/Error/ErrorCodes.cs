namespace kho.be.shared.HttpRequest.Error
{
    // Dải mã: căn bản 1–99 và 400–500, Auth 101–199, Core 201–299; nghiệp vụ kho: thu nộp 1001–1999, bảo quản 2001–2999,
    // sử dụng 3001–3999, huỷ / danh mục / báo cáo 4001–4999, ký số 5001–5999, đóng gói 6001–6999.
    // Ký số / đóng gói giữ số đuôi như web thi công (601 → 5601, 701 → 6701) để đối chiếu
    public static class ErrorCodes
    {
        public const int System = 1;
        public const int BadRequest = 400;
        public const int Unauthorized = 401;
        public const int NotFound = 404;
        public const int Found = 409;
        public const int ConcurrencyConflict = 423;
        public const int InternalServerError = 500;

        // Auth giữ số như web thi công để FE dùng chung ý nghĩa
        public const int AuthInvalidPassword = 101;
        public const int AuthErrorCreateUser = 102;
        public const int AuthErrorUserNotFound = 103;
        public const int AuthErrorCreateRole = 104;
        public const int AuthErrorRoleNotFound = 105;
        public const int AuthErrorUpdateUser = 106;
        public const int AuthErrorDeleteUser = 107;
        public const int AuthErrorChangePassword = 108;
        public const int AuthErrorSendAccountMailFailed = 110;

        public const int CoreErrorAuditLogNotFound = 201;
        public const int CoreErrorSheetNotFound = 204;
        public const int CoreErrorStorageNotConfigured = 208;
        public const int CoreErrorUploadFileFailed = 209;
        public const int CoreErrorDownloadFileFailed = 210;
        public const int CoreErrorBackgroundJobUnavailable = 211;
        public const int CoreErrorBackgroundTaskRunning = 212;
        public const int CoreErrorBackgroundTaskNotFound = 213;
        public const int CoreErrorNotificationNotFound = 214;
        public const int CoreErrorBackgroundTaskClosed = 215;
        public const int CoreErrorExcelFileInvalid = 216;

        public const int ArchiveErrorFondsNotFound = 2001;
        public const int ArchiveErrorFondsCodeExists = 2002;
        public const int ArchiveErrorFondsCodeInvalid = 2003;
        public const int ArchiveErrorFondsAgencyRequired = 2004;
        public const int ArchiveErrorFondsHasAccession = 2005;
        public const int ArchiveErrorFondsClosed = 2006;
        public const int ArchiveErrorGroupMaxLevel = 2007;
        public const int ArchiveErrorGroupHasDossier = 2008;
        public const int ArchiveErrorGroupNotDeletable = 2009;
        public const int ArchiveErrorGroupSystem = 2010;
        public const int ArchiveErrorGroupNotFound = 2011;
        public const int ArchiveErrorFondsCloseReasonRequired = 2012;
        public const int ArchiveErrorFondsValueInvalid = 2013;

        public const int ArchiveErrorDossierNotFound = 2101;
        public const int ArchiveErrorDocumentNotFound = 2102;
        public const int ArchiveErrorAccessionNotFound = 2103;
        public const int ArchiveErrorFondsClosedForImport = 2104;
        public const int ArchiveErrorFondsAgencyMismatch = 2105;
        public const int ArchiveErrorZipOnly = 2106;
        public const int ArchiveErrorUploadTooLarge = 2107;
        public const int ArchiveErrorAccessionNotDeletable = 2108;
        public const int ArchiveErrorAipNotBuilt = 2109;
        public const int ArchiveErrorNotPendingDuplicate = 2121;
        public const int ArchiveErrorReasonRequired = 2122;
        public const int ArchiveErrorFieldNotFilterable = 2131;
        public const int ArchiveErrorConditionInvalid = 2132;
        public const int ArchiveErrorDuplicateDecisionInvalid = 2133;
        public const int ArchiveErrorSuffixFileCodeTooLong = 2134;
        public const int ArchiveErrorSuffixDocIdTooLong = 2135;
        public const int ArchiveErrorDossierNotActive = 2141;
        public const int ArchiveErrorNoChange = 2142;
        public const int ArchiveErrorDossierMaintenanceTooShort = 2143;
        public const int ArchiveErrorDocumentMaintenanceTooLong = 2144;
        public const int ArchiveErrorFieldNotEditable = 2145;
        public const int ArchiveErrorFieldValueInvalid = 2146;
        public const int ArchiveErrorEditReasonRequired = 2147;
        public const int ArchiveErrorEditLogNotFound = 2148;
        public const int ArchiveErrorEditLogNotRestorable = 2149;
        public const int ArchiveErrorStartAfterEnd = 2150;
        public const int ArchiveErrorAipUpToDate = 2151;
        public const int ArchiveErrorMoveDossierNotActive = 2161;
        public const int ArchiveErrorMoveDossierFondsMismatch = 2162;
        public const int ArchiveErrorMoveDossierSameGroup = 2163;
        public const int ArchiveErrorMoveGroupFondsMismatch = 2164;
        public const int ArchiveErrorMoveReasonRequired = 2165;
        public const int ArchiveErrorMoveGroupHasChildren = 2166;

        public const int ArchiveErrorTopicNotFound = 2201;
        public const int SubmissionErrorRegistrationNotFound = 1001;
        public const int SubmissionErrorAgencyNotActive = 1002;
        public const int SubmissionErrorRegistrationNotEditable = 1003;
        public const int SubmissionErrorRegistrationMissingFields = 1004;
        public const int SubmissionErrorCatalogOrLetterMissing = 1005;
        public const int SubmissionErrorCatalogSecret = 1006;
        public const int SubmissionErrorCatalogDuplicateCode = 1007;
        public const int SubmissionErrorRegistrationNotWaiting = 1008;
        public const int SubmissionErrorReturnCommentRequired = 1009;
        public const int SubmissionErrorRejectReasonRequired = 1010;
        public const int SubmissionErrorFondsInvalid = 1011;
        public const int SubmissionErrorCatalogExcelInvalid = 1012;
        public const int SubmissionErrorRequestLetterNotPdf = 1013;
        public const int SubmissionErrorRegistrationValueInvalid = 1014;
        public const int SubmissionErrorCatalogItemNotFound = 1015;
        public const int SubmissionErrorPackageNotAllowed = 1051;
        public const int SubmissionErrorPackageNotDeletable = 1052;
        public const int SubmissionErrorPackageNotFound = 1053;
        public const int SubmissionErrorPackageZipOnly = 1054;
        public const int SubmissionErrorPackageRangeInvalid = 1055;
        public const int SubmissionErrorAttachmentInvalid = 1056;
        public const int SubmissionErrorAttachmentLocked = 1057;

        public const int ArchiveErrorTopicNameExists = 2202;
        public const int ArchiveErrorTopicDossierNotActive = 2203;
        public const int ArchiveErrorTopicNameRequired = 2204;
        public const int ArchiveErrorFileLinkNotShared = 2301;
        public const int ArchiveErrorFileLinkOriginalNotInGroup = 2302;
        public const int ArchiveErrorFileLinkReasonRequired = 2303;
        public const int ArchiveErrorFileLinkDossierNotActive = 2304;
        public const int ArchiveErrorFileLinkAlreadyOriginal = 2305;

        public const int UsageErrorAccessLogDateRangeInvalid = 3061;
        public const int UsageErrorAccessLogExportTooMany = 3062;

        public const int CategoryErrorAgencyCodeExists = 4001;
        public const int CategoryErrorAgencyHasAccession = 4002;
        public const int CategoryErrorAgencyInactive = 4003;
        public const int CategoryErrorAgencyNotFound = 4004;
        public const int CategoryErrorAgencyCodeInvalid = 4005;
        public const int CategoryErrorAgencyShortNameRequired = 4006;

        public const int DigitalSignatureErrorTemplateNotFound = 5601;
        public const int DigitalSignatureErrorInvalidTemplatePositionKind = 5602;
        public const int DigitalSignatureErrorTemplatePositionOutOfPage = 5603;
        public const int DigitalSignatureErrorSigningBatchNotFound = 5604;
        public const int DigitalSignatureErrorSignedFolderNameRequired = 5605;
        public const int DigitalSignatureErrorSigningBatchStarted = 5607;
        public const int DigitalSignatureErrorSigningBatchRunning = 5608;
        public const int DigitalSignatureErrorCertificateRequired = 5609;
        public const int DigitalSignatureErrorSigningBatchFileNotFound = 5610;
        public const int DigitalSignatureErrorSigningBatchFileNotDeletable = 5611;
        public const int DigitalSignatureErrorInvalidTemplateImage = 5612;
        public const int DigitalSignatureErrorPluginSetupMissing = 5613;
        public const int DigitalSignatureErrorInvalidCertificate = 5614;
        public const int DigitalSignatureErrorUntrustedCertificate = 5615;
        public const int DigitalSignatureErrorSigningBatchNotOwned = 5616;
        public const int DigitalSignatureErrorTooManyUploadFiles = 5617;
        public const int CategoryErrorDocumentTypeNotFound = 4101;
        public const int CategoryErrorFieldCodeInvalid = 4102;
        public const int CategoryErrorFieldCodeExists = 4103;
        public const int CategoryErrorFieldHasData = 4104;
        public const int CategoryErrorFieldAllowEditLocked = 4105;
        public const int CategoryErrorFieldNotInternal = 4106;
        public const int CategoryErrorFieldMaxLengthRequired = 4107;
        public const int CategoryErrorFieldDataTypeInvalid = 4108;
        public const int CategoryErrorFieldNotFound = 4109;
        public const int CategoryErrorCopyFromSelf = 4110;
        public const int CategoryErrorRuleNotFound = 4201;
        public const int CategoryErrorRuleValueInvalid = 4202;
        public const int CategoryErrorHolidayYearConfirmed = 4203;
        public const int CategoryErrorHolidayNotFound = 4204;
        public const int CategoryErrorHolidayDateRange = 4205;
        public const int CategoryErrorHolidayOutOfYear = 4206;
        public const int CategoryErrorLunarDateInvalid = 4207;
        public const int CategoryErrorHolidayDayCount = 4208;
        public const int CategoryErrorCompensatoryWorkNotWeekend = 4209;
        public const int CategoryErrorHolidayYearNotFound = 4210;
        public const int CategoryErrorFormTemplateNotFound = 4301;
        public const int CategoryErrorFormTextKeyInvalid = 4302;
        public const int CategoryErrorFormTextRequired = 4303;
        public const int CategoryErrorFormTextTooLong = 4304;
        public const int CategoryErrorFormPdfRenderFailed = 4305;

        public const int DigitalSignatureErrorSigningBatchNotSignable = 5618;
        public const int DigitalSignatureErrorSigningSessionNotOpen = 5619;
        public const int DigitalSignatureErrorSigningCertificateMismatch = 5620;
        public const int DigitalSignatureErrorSigningBatchEmpty = 5621;
        public const int DigitalSignatureErrorSigningBatchNotRunning = 5622;
        public const int DigitalSignatureErrorSigningBatchFinished = 5623;
        public const int DigitalSignatureErrorSignedFileNotReady = 5624;
        public const int DigitalSignatureErrorPdfUnsupported = 5625;
        public const int DigitalSignatureErrorPdfEncrypted = 5626;
        public const int DigitalSignatureErrorPdfLocked = 5627;
        public const int DigitalSignatureErrorPdfAlreadySigned = 5628;
        public const int DigitalSignatureErrorSignatureTooLarge = 5629;
        public const int DigitalSignatureErrorTimestampFailed = 5630;
        public const int DigitalSignatureErrorSignatureInvalid = 5631;
        public const int DigitalSignatureErrorSignatureRejected = 5632;
        public const int DigitalSignatureErrorTemplateImageUnreadable = 5633;
        public const int DigitalSignatureErrorSigningRequestTimeout = 5634;
        public const int DigitalSignatureErrorAppearanceBuildFailed = 5635;
        public const int DigitalSignatureErrorCertificateRevoked = 5636;
        public const int DigitalSignatureErrorCertificateStatusUnavailable = 5637;
        public const int DigitalSignatureErrorInvalidTemplateKind = 5638;
        public const int DigitalSignatureErrorOtherBatchSigning = 5640;
        public const int DigitalSignatureErrorCertificateNotRsa = 5641;
        public const int DigitalSignatureErrorCertificatePolicyNotAllowed = 5642;
        public const int DigitalSignatureErrorTemplatePageNotFound = 5643;
        public const int DigitalSignatureErrorVerifyFileInvalid = 5644;
        public const int DigitalSignatureErrorZipNoSignedFile = 5645;
        public const int DigitalSignatureErrorSigningBatchNotDeletable = 5647;
        public const int DigitalSignatureErrorOwnerNotConfirmed = 5651;
        public const int DigitalSignatureErrorTemplateNotConfigured = 5652;
        public const int DigitalSignatureErrorCertificateKeyTooShort = 5653;

        public const int PackagingErrorPackageTypeInvalid = 6701;
        public const int PackagingErrorMetadataTypeInvalid = 6702;
        public const int PackagingErrorSchemaFieldNotFound = 6703;
        public const int PackagingErrorSessionStartInvalid = 6704;
        public const int PackagingErrorSessionFinished = 6705;
        public const int PackagingErrorSessionNotFound = 6706;
        public const int PackagingErrorSessionNotPending = 6707;
        public const int PackagingErrorUploadFileCountInvalid = 6708;
        public const int PackagingErrorRelativePathsRequired = 6709;
        public const int PackagingErrorBuildInvalid = 6710;
        public const int PackagingErrorBuildRunning = 6711;
        public const int PackagingErrorFondsCodeInvalid = 6712;
        public const int PackagingErrorArchiveInvalid = 6713;
    }
}
