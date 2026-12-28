using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Cây quyền là nguồn chuẩn trong code: mỗi lần khởi động đồng bộ bảng Permission theo danh sách này
    public static class SeedPermission
    {
        private static readonly (string Key, string Description, string? ParentKey, string Module)[] DefaultPermissions =
        [
            (PermissionConstants.MENU_AUTH, "Menu quản trị hệ thống", null, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_USER, "Menu quản lý người dùng", PermissionConstants.MENU_AUTH, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_VIEW, "Xem danh sách và thông tin chi tiết người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_CREATE, "Tạo mới tài khoản người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_UPDATE, "Cập nhật thông tin và vai trò của người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_DELETE, "Xóa tài khoản người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_ROLE, "Menu quản lý vai trò", PermissionConstants.MENU_AUTH, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_VIEW, "Xem danh sách và thông tin chi tiết vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_CREATE, "Tạo mới vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_UPDATE, "Cập nhật tên và mô tả vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_DELETE, "Xóa vai trò khỏi hệ thống", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_ASSIGN_PERMISSION, "Gán hoặc thu hồi quyền của vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_PERMISSION, "Menu quản lý quyền", PermissionConstants.MENU_AUTH, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_PERMISSION_VIEW, "Xem danh sách quyền trong hệ thống", PermissionConstants.MENU_PERMISSION, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_CORE, "Menu hệ thống", null, PermissionConstants.MODULE_CORE),
            (PermissionConstants.MENU_AUDIT_LOG, "Menu nhật ký hệ thống", PermissionConstants.MENU_CORE, PermissionConstants.MODULE_CORE),
            (PermissionConstants.FUNCTION_AUDIT_LOG_VIEW, "Xem danh sách và thông tin chi tiết nhật ký hệ thống", PermissionConstants.MENU_AUDIT_LOG, PermissionConstants.MODULE_CORE),
            (PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW, "Xem danh sách và chi tiết tác vụ nền", PermissionConstants.MENU_CORE, PermissionConstants.MODULE_CORE),
            (PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE, "Quản lý chỉ mục tìm kiếm: xem tình trạng, thử lại hồ sơ lỗi, dựng lại toàn bộ", PermissionConstants.MENU_CORE, PermissionConstants.MODULE_CORE),
            (PermissionConstants.FUNCTION_DASHBOARD_VIEW, "Xem trang chủ số liệu và xuất báo cáo thống kê theo kỳ", PermissionConstants.MENU_CORE, PermissionConstants.MODULE_CORE),

            (PermissionConstants.MENU_THU_NOP, "Menu thu nộp hồ sơ", null, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.MENU_SUBMISSION_REGISTRATION, "Menu đăng ký nộp hồ sơ, tài liệu", PermissionConstants.MENU_THU_NOP, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, "Cơ quan nộp lập, sửa, gửi đăng ký nộp của cơ quan mình", PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_REGISTRATION_VIEW, "Xem mọi đăng ký nộp đã gửi", PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_REGISTRATION_REVIEW, "Xét đăng ký nộp: ý kiến mục lục, trả lại, đồng ý, từ chối", PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, "Tiếp nhận và xử lý nghiệp vụ hồ sơ thu nộp; nhận tin đăng ký đã nộp đủ mục lục", PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_SUBMISSION_APPROVE, "Lãnh đạo phê duyệt hồ sơ thu nộp, ban hành quyết định phê duyệt", PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.MENU_SUBMISSION_DUE, "Menu nguồn nộp đến hạn", PermissionConstants.MENU_THU_NOP, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW, "Xem cơ quan nộp đến hạn, quá hạn nộp", PermissionConstants.MENU_SUBMISSION_DUE, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.FUNCTION_SUBMISSION_REPORT_VIEW, "Cơ quan quản lý nhà nước xem hồ sơ quá trình của đăng ký đã được báo cáo", PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.MENU_BAO_QUAN, "Menu bảo quản", null, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_SU_DUNG, "Menu sử dụng tài liệu", null, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_HUY, "Menu huỷ tài liệu hết giá trị", null, PermissionConstants.MODULE_HUY),
            (PermissionConstants.MENU_DISPOSAL_LIST, "Menu danh mục tài liệu hết giá trị", PermissionConstants.MENU_HUY, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW, "Xem và kết xuất danh mục tài liệu hết giá trị", PermissionConstants.MENU_DISPOSAL_LIST, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE, "Quét hồ sơ hết hạn, sửa ghi chú, gia hạn trong danh mục hết giá trị", PermissionConstants.MENU_DISPOSAL_LIST, PermissionConstants.MODULE_HUY),
            (PermissionConstants.MENU_DISPOSAL, "Menu đề nghị và quyết định huỷ tài liệu", PermissionConstants.MENU_HUY, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_VIEW, "Xem đề nghị huỷ, ý kiến thẩm định, quyết định và lưu vết huỷ", PermissionConstants.MENU_DISPOSAL, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_PROPOSE, "Lập và trình đề nghị huỷ từ danh mục hết giá trị", PermissionConstants.MENU_DISPOSAL, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_APPRAISE, "Cơ quan quản lý nhà nước nhập ý kiến thẩm định đề nghị huỷ", PermissionConstants.MENU_DISPOSAL, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_DECIDE, "Ban hành quyết định huỷ sau khi có ý kiến thẩm định", PermissionConstants.MENU_DISPOSAL, PermissionConstants.MODULE_HUY),
            (PermissionConstants.FUNCTION_DISPOSAL_EXECUTE, "Thực hiện huỷ tài liệu theo quyết định", PermissionConstants.MENU_DISPOSAL, PermissionConstants.MODULE_HUY),
            (PermissionConstants.MENU_ACCESS_LOG, "Menu nhật ký truy cập tài liệu", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_ACCESS_LOG_VIEW, "Xem và xuất nhật ký truy cập tài liệu", PermissionConstants.MENU_ACCESS_LOG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_SEARCH, "Menu tra cứu tài liệu đã công bố", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_SEARCH, "Tra cứu hồ sơ đã công bố và xem bản đọc toàn văn", PermissionConstants.MENU_SEARCH, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_READER, "Menu độc giả", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_READER_VIEW, "Xem danh sách và hồ sơ đăng ký độc giả", PermissionConstants.MENU_READER, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_READER_APPROVE, "Duyệt, từ chối, khoá tài khoản độc giả và gán loại độc giả", PermissionConstants.MENU_READER, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_USAGE_REQUEST, "Menu phiếu yêu cầu sử dụng tài liệu", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE, "Độc giả lập và gửi phiếu yêu cầu đọc, sao, cung cấp thông tin", PermissionConstants.MENU_USAGE_REQUEST, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, "Tiếp nhận, xét duyệt phiếu yêu cầu và trình tài liệu có điều kiện", PermissionConstants.MENU_USAGE_REQUEST, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE, "Lãnh đạo lưu trữ phê duyệt phiếu yêu cầu đọc, sao sau ý kiến của viên chức phục vụ độc giả", PermissionConstants.MENU_USAGE_REQUEST, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE, "Cơ quan quản lý nhà nước xét duyệt tài liệu tiếp cận có điều kiện", PermissionConstants.MENU_USAGE_REQUEST, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_COPY_ISSUE, "Cấp bản đọc, bản sao, bản sao có xác thực và gói DIP", PermissionConstants.MENU_USAGE_REQUEST, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_INFO_APPROVE, "Phê duyệt kết quả cung cấp thông tin trước khi trả độc giả", PermissionConstants.MENU_USAGE_REQUEST, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_TRACKING, "Menu theo dõi trạng thái và hạn xử lý", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_TRACKING_VIEW, "Xem bảng theo dõi trạng thái và hạn của đăng ký nộp, phiếu yêu cầu", PermissionConstants.MENU_TRACKING, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_LEDGER, "Menu sổ sử dụng tài liệu", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_LEDGER_VIEW, "Xem và xuất sổ đăng ký độc giả, phiếu yêu cầu, xác thực", PermissionConstants.MENU_LEDGER, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_DANH_MUC, "Menu danh mục", null, PermissionConstants.MODULE_DANH_MUC),

            (PermissionConstants.MENU_FONDS, "Menu phông lưu trữ", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_FONDS_VIEW, "Xem danh sách, chi tiết và phương án phân loại của phông", PermissionConstants.MENU_FONDS, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_FONDS_UPDATE, "Thêm, sửa, đóng phông và sửa cây nhóm phân loại", PermissionConstants.MENU_FONDS, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_DOSSIER, "Menu hồ sơ lưu trữ", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_DOCUMENT, "Menu văn bản lưu trữ", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_ARCHIVE_VIEW, "Xem hồ sơ, văn bản lưu trữ, tệp và lịch sử xử lý", PermissionConstants.MENU_DOSSIER, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_ARCHIVE_UPDATE, "Sửa đặc tả, khôi phục, chuyển nhóm, cập nhật AIP và hồ sơ gốc", PermissionConstants.MENU_DOSSIER, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_ARCHIVE_DUPLICATE, "Quyết hồ sơ trùng (tiếp nhận / không tiếp nhận)", PermissionConstants.MENU_DOSSIER, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_ARCHIVE_IMPORT, "Nạp gói SIP vào kho", PermissionConstants.MENU_DOSSIER, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_ARCHIVE_INTERNAL_VIEW, "Xem hồ sơ chờ xử lý trùng, xem xét hủy, không tiếp nhận và tải gói AIP", PermissionConstants.MENU_DOSSIER, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_TOPIC, "Menu chuyên đề", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_TOPIC_VIEW, "Xem chuyên đề và hồ sơ thuộc chuyên đề", PermissionConstants.MENU_TOPIC, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_TOPIC_UPDATE, "Thêm, sửa, xoá chuyên đề và gắn, bỏ hồ sơ", PermissionConstants.MENU_TOPIC, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_INTEGRITY, "Menu kiểm tra tài liệu", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_INTEGRITY_VIEW, "Xem kế hoạch, đợt kiểm tra tài liệu, lỗi và tải biên bản", PermissionConstants.MENU_INTEGRITY, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_INTEGRITY_UPDATE, "Lập kế hoạch, chạy đợt kiểm, đánh dấu khắc phục và ghi đề xuất biên bản", PermissionConstants.MENU_INTEGRITY, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_STORAGE_MEDIUM, "Menu sổ phương tiện lưu trữ", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW, "Xem sổ phương tiện lưu trữ và hạn chuyển đổi", PermissionConstants.MENU_STORAGE_MEDIUM, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_STORAGE_MEDIUM_UPDATE, "Thêm, sửa, đổi trạng thái, xoá phương tiện lưu trữ", PermissionConstants.MENU_STORAGE_MEDIUM, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_BACKUP, "Menu sao lưu và phục hồi", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_BACKUP_VIEW, "Xem lượt sao lưu, nhật ký, biên bản sao lưu và sự cố", PermissionConstants.MENU_BACKUP, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_BACKUP_UPDATE, "Chạy sao lưu, kiểm kết quả, ghi sự cố và phục hồi", PermissionConstants.MENU_BACKUP, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_SIGNATURE_CHECK, "Menu kiểm tra chữ ký số tài liệu lưu trữ", PermissionConstants.MENU_BAO_QUAN, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW, "Xem kết quả kiểm chữ ký số và phiên bản tệp", PermissionConstants.MENU_SIGNATURE_CHECK, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE, "Chạy kiểm chữ ký số và gia hạn dấu thời gian lưu trữ cho văn bản sắp hết hạn bảo vệ", PermissionConstants.MENU_SIGNATURE_CHECK, PermissionConstants.MODULE_BAO_QUAN),

            (PermissionConstants.MENU_PUBLISH, "Menu công bố tài liệu", PermissionConstants.MENU_SU_DUNG, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_PUBLISH_VIEW, "Xem đề xuất công bố và hồ sơ của đề xuất", PermissionConstants.MENU_PUBLISH, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_PUBLISH_PROPOSE, "Đề xuất mức công bố, khoanh vùng cho hồ sơ", PermissionConstants.MENU_PUBLISH, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.FUNCTION_PUBLISH_APPROVE, "Duyệt, từ chối đề xuất công bố, hạ mức công bố và bật trưng bày chuyên đề", PermissionConstants.MENU_PUBLISH, PermissionConstants.MODULE_SU_DUNG),

            (PermissionConstants.MENU_AGENCY, "Menu cơ quan nộp", PermissionConstants.MENU_DANH_MUC, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_AGENCY_VIEW, "Xem danh sách, chi tiết và tài khoản của cơ quan nộp", PermissionConstants.MENU_AGENCY, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_AGENCY_UPDATE, "Thêm, sửa, đổi trạng thái cơ quan nộp và cấp tài khoản cơ quan nộp", PermissionConstants.MENU_AGENCY, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.MENU_DOCUMENT_TYPE, "Menu loại tài liệu", PermissionConstants.MENU_DANH_MUC, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW, "Xem loại văn bản và trường của từng loại", PermissionConstants.MENU_DOCUMENT_TYPE, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE, "Sửa trường của loại văn bản, thêm / sửa / xoá trường nội bộ, chép cấu hình", PermissionConstants.MENU_DOCUMENT_TYPE, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.MENU_RULE, "Menu quy tắc nghiệp vụ", PermissionConstants.MENU_DANH_MUC, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_RULE_VIEW, "Xem quy tắc nghiệp vụ, lịch nghỉ và quy tắc ngày lễ", PermissionConstants.MENU_RULE, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_RULE_UPDATE, "Sửa giá trị quy tắc, sinh / sửa / xác nhận lịch nghỉ, sửa quy tắc ngày lễ và cài đặt sinh lịch", PermissionConstants.MENU_RULE, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.MENU_FORM_TEMPLATE, "Menu biểu mẫu", PermissionConstants.MENU_DANH_MUC, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW, "Xem biểu mẫu và xem trước PDF", PermissionConstants.MENU_FORM_TEMPLATE, PermissionConstants.MODULE_DANH_MUC),
            (PermissionConstants.FUNCTION_FORM_TEMPLATE_UPDATE, "Sửa ô chữ của biểu mẫu", PermissionConstants.MENU_FORM_TEMPLATE, PermissionConstants.MODULE_DANH_MUC),

            (PermissionConstants.MENU_DIGITAL_SIGNATURE, "Menu ký số", null, PermissionConstants.MODULE_DIGITAL_SIGNATURE),

            (PermissionConstants.MENU_TEMPLATE, "Menu quản lý mẫu chữ ký", PermissionConstants.MENU_DIGITAL_SIGNATURE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_TEMPLATE_VIEW, "Xem danh sách và chi tiết mẫu chữ ký", PermissionConstants.MENU_TEMPLATE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_TEMPLATE_CREATE, "Tạo mới mẫu chữ ký", PermissionConstants.MENU_TEMPLATE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_TEMPLATE_UPDATE, "Cập nhật mẫu chữ ký và cấu hình ký", PermissionConstants.MENU_TEMPLATE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_TEMPLATE_DELETE, "Xóa mẫu chữ ký", PermissionConstants.MENU_TEMPLATE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),

            (PermissionConstants.MENU_SIGNING_BATCH, "Menu lô ký số", PermissionConstants.MENU_DIGITAL_SIGNATURE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_SIGNING_BATCH_VIEW, "Xem lô ký và danh sách file", PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_SIGNING_BATCH_CREATE, "Tạo lô ký và tải file lên", PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_SIGNING_BATCH_SIGN, "Ký số lô (mở / đóng phiên, bắt đầu, tạm dừng, huỷ)", PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_SIGNING_BATCH_DELETE, "Xóa lô ký và file khỏi lô ký", PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.MODULE_DIGITAL_SIGNATURE),

            (PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY, "Kiểm tra chữ ký số của một file PDF và chẩn đoán dịch vụ ký", PermissionConstants.MENU_DIGITAL_SIGNATURE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),
            (PermissionConstants.FUNCTION_SYSTEM_SIGN, "Ký số văn bản trên kho: quyết định, biên bản, bản sao có xác thực và tệp lưu trữ chưa ký", PermissionConstants.MENU_DIGITAL_SIGNATURE, PermissionConstants.MODULE_DIGITAL_SIGNATURE),

            (PermissionConstants.MENU_PACKAGING, "Menu đóng gói", null, PermissionConstants.MODULE_PACKAGING),

            (PermissionConstants.MENU_PACKAGE_CONFIG, "Menu cấu hình metadata đóng gói", PermissionConstants.MENU_PACKAGING, PermissionConstants.MODULE_PACKAGING),
            (PermissionConstants.FUNCTION_PACKAGE_CONFIG_VIEW, "Xem cấu hình metadata và tải Excel mẫu", PermissionConstants.MENU_PACKAGE_CONFIG, PermissionConstants.MODULE_PACKAGING),

            (PermissionConstants.MENU_PACKAGE_BUILD, "Menu đóng gói tài liệu", PermissionConstants.MENU_PACKAGING, PermissionConstants.MODULE_PACKAGING),
            (PermissionConstants.FUNCTION_PACKAGE_BUILD, "Tải thư mục lên, kiểm tra và dựng gói", PermissionConstants.MENU_PACKAGE_BUILD, PermissionConstants.MODULE_PACKAGING),
        ];

        // Xoá cứng quyền không còn trong danh sách (kèm dòng cấp quyền đó), thêm quyền mới, cập nhật mô tả / cha / module quyền đã có;
        // trả key vừa thêm để cấp quyền mặc định cho vai trò nghiệp vụ
        public static List<string> Seed(KhoDbContext dbContext)
        {
            var defaultKeys = DefaultPermissions.Select(p => p.Key).ToHashSet();
            var existingPermissions = dbContext.Permissions.IgnoreQueryFilters().ToDictionary(p => p.Key);
            var obsoleteKeys = existingPermissions.Keys.Where(key => !defaultKeys.Contains(key)).ToList();
            var addedKeys = new List<string>();
            var modifiedKeys = new List<string>();

            if (obsoleteKeys.Count > 0)
            {
                dbContext.RolePermissions.RemoveRange(dbContext.RolePermissions.IgnoreQueryFilters().Where(rp => obsoleteKeys.Contains(rp.PermissionKey)));
                dbContext.Permissions.RemoveRange(obsoleteKeys.Select(key => existingPermissions[key]));
            }
            foreach (var (key, description, parentKey, module) in DefaultPermissions)
            {
                if (!existingPermissions.TryGetValue(key, out var existing))
                {
                    dbContext.Permissions.Add(new Permission
                    {
                        Key = key,
                        Description = description,
                        ParentKey = parentKey,
                        Module = module,
                        CreatedBy = AuditLogConstants.SYSTEM_USER,
                    });
                    addedKeys.Add(key);
                    continue;
                }
                if (existing.Description != description || existing.ParentKey != parentKey || existing.Module != module || existing.Deleted)
                {
                    existing.Description = description;
                    existing.ParentKey = parentKey;
                    existing.Module = module;
                    existing.Deleted = false;
                    existing.DeletedBy = null;
                    existing.DeletedDate = null;
                    modifiedKeys.Add(key);
                }
            }
            if (obsoleteKeys.Count == 0 && addedKeys.Count == 0 && modifiedKeys.Count == 0)
            {
                return addedKeys;
            }
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_PERMISSION,
                ActionType = AuditLogConstants.ACTION_TYPE_UPDATE,
                Content = "Đồng bộ danh sách quyền theo cấu hình hệ thống",
                OldData = AuditLogUtils.ToJson(new { Deleted = obsoleteKeys }),
                NewData = AuditLogUtils.ToJson(new { Added = addedKeys, Modified = modifiedKeys }),
                Source = nameof(SeedPermission),
                CreatedDate = DateTimeUtils.GetVietnamTime(),
            });
            dbContext.SaveChanges();
            return addedKeys;
        }
    }
}
