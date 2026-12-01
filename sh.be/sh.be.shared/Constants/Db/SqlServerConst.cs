using sh.be.shared.Constants.Construction;

namespace sh.be.shared.Constants.Db
{
    public static class SqlServerConst
    {
        public const string BINARY_COLLATION = "Latin1_General_BIN2";

        // Khoá cặp dự án + loại văn bản ({0} ProjectId, {1} DocumentTypeId); quá IMPORT_LOCK_TIMEOUT_MILLISECONDS thì SQL báo 1222
        public static readonly string LOCK_PAIR_SQL =
            $"SET LOCK_TIMEOUT {SubmissionConst.IMPORT_LOCK_TIMEOUT_MILLISECONDS}; "
            + "SELECT ProjectId FROM [construction].[ProjectDocumentType] WITH (UPDLOCK, HOLDLOCK) WHERE ProjectId = {0} AND DocumentTypeId = {1}; "
            + "SET LOCK_TIMEOUT -1;";
        public const string LOCK_SUBMISSIONS_SQL = "SELECT * FROM [construction].[Submission] WITH (UPDLOCK, ROWLOCK)";

        // Khoá ứng dụng theo phiên ({0} tên khoá), không chờ: trả < 0 khi đã có phiên khác giữ
        public const string TRY_APP_LOCK_SQL =
            "DECLARE @result int; "
            + "EXEC @result = sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; "
            + "SELECT @result AS [Value];";
        public const string RELEASE_APP_LOCK_SQL = "EXEC sp_releaseapplock @Resource = {0}, @LockOwner = 'Session';";
    }
}
