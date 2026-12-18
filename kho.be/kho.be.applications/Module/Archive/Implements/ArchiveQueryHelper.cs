using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.EntityFrameworkCore;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;

namespace kho.be.applications.Module.Archive.Implements
{
    public static class ArchiveQueryHelper
    {
        // Nhóm và mọi nhóm con cháu của nó (lọc hồ sơ / văn bản theo nhóm gồm cả nhóm con)
        public static List<int> FindGroupWithDescendantIds(KhoDbContext khoDbContext, int groupId)
        {
            var fondsId = khoDbContext.FondsGroups.Where(g => g.Id == groupId).Select(g => (int?)g.FondsId).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            var childrenByParent = khoDbContext.FondsGroups.Where(g => g.FondsId == fondsId && g.ParentId != null)
                .Select(g => new { g.Id, ParentId = g.ParentId!.Value }).AsEnumerable()
                .GroupBy(g => g.ParentId).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
            var result = new List<int> { groupId };
            for (var i = 0; i < result.Count; i++)
            {
                result.AddRange(childrenByParent.GetValueOrDefault(result[i]) ?? []);
            }
            return result;
        }

        // Đường dẫn nhóm từ nhóm gốc tới nhóm chứa hồ sơ (gồm nhóm đã xoá mềm để không đứt đường dẫn)
        public static List<ArchiveDossierGroupPathDto> FindGroupPath(KhoDbContext khoDbContext, int fondsId, int groupId)
        {
            var groups = khoDbContext.FondsGroups.IgnoreQueryFilters().Where(g => g.FondsId == fondsId)
                .Select(g => new { g.Id, g.ParentId, g.Name }).ToDictionary(g => g.Id);
            var groupPath = new List<ArchiveDossierGroupPathDto>();
            int? currentGroupId = groupId;
            while (currentGroupId is int id && groups.TryGetValue(id, out var group) && groupPath.Count <= groups.Count)
            {
                groupPath.Insert(0, new ArchiveDossierGroupPathDto { Id = group.Id, Name = group.Name });
                currentGroupId = group.ParentId;
            }
            return groupPath;
        }

        // Tên mã danh mục của các nhóm mã: (nhóm, mã) → tên
        public static Dictionary<(string Group, string Code), string> FindCodeNames(KhoDbContext khoDbContext, List<string> codeGroups)
        {
            return khoDbContext.PackageCodeValues.Where(c => codeGroups.Contains(c.CodeGroup))
                .Select(c => new { c.CodeGroup, c.Code, c.Name }).AsEnumerable()
                .GroupBy(c => (c.CodeGroup, c.Code)).ToDictionary(g => g.Key, g => g.First().Name);
        }

        // Tên của một mã trong nhóm mã; không có thì null
        public static string? FindCodeName(Dictionary<(string Group, string Code), string> codeNames, string? codeGroup, string? code)
        {
            return codeGroup != null && code != null && codeNames.TryGetValue((codeGroup, code), out var name) ? name : null;
        }
    }
}
