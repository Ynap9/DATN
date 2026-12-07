using sh.be.shared.Constants.Auth;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Operation.Wages.Services
{
    public static class WageDomainService
    {
        public static HashSet<int> FindLeadingDocumentTypeIds(IEnumerable<WageMember> members, string userId)
        {
            return members
                .Where(m => m.Role == RoleConstants.ROLE_LEADER && m.IsActive && !m.IsRemoved && m.UserId == userId)
                .Select(m => m.DocumentTypeId)
                .ToHashSet();
        }

        // Admin, hoặc Leader của cặp thấy giá công ty mọi dòng của cặp
        public static bool CanViewCompanyPrice(WageMember member, bool isAdmin, HashSet<int> leadingDocumentTypeIds)
        {
            return isAdmin || leadingDocumentTypeIds.Contains(member.DocumentTypeId);
        }

        public static bool CanViewMember(WageMember member, string currentUserId, bool isAdmin, HashSet<int> leadingDocumentTypeIds)
        {
            return member.UserId == currentUserId || CanViewCompanyPrice(member, isAdmin, leadingDocumentTypeIds);
        }

        public static decimal CalculateAmount(int quantity, decimal? price)
        {
            return quantity * (price ?? 0m);
        }

        // Khối lượng Data = ô có dữ liệu của trường tính tiền, QA = lượt chấm (dự án không QA thì QA không có khối lượng); thành tiền = khối lượng × đơn giá.
        // Thực nhận được đặt khi chưa có giá công ty nên thiếu giá công ty thì thành tiền công ty null, không phải 0
        public static WageLine CalculateLine(string role, bool isQaEnabled, int fieldCount, int reviewCount, decimal? actualPrice, decimal? companyPrice,
            bool canViewCompanyPrice)
        {
            var quantity = role == RoleConstants.ROLE_DATA ? fieldCount : isQaEnabled ? reviewCount : 0;
            return new WageLine(quantity, CalculateAmount(quantity, actualPrice),
                canViewCompanyPrice && companyPrice.HasValue ? CalculateAmount(quantity, companyPrice) : null);
        }

        public static void EnsureCanExport(bool isAdmin)
        {
            if (!isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ Admin được xuất Excel tiền công");
            }
        }
    }

    public record WageMember(int DocumentTypeId, string UserId, string Role, bool IsActive, bool IsRemoved);

    public record WageLine(int Quantity, decimal ActualAmount, decimal? CompanyAmount);
}
