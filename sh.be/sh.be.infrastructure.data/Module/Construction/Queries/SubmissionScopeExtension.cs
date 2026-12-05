using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.shared.Constants.Construction;

namespace sh.be.infrastructure.data.Module.Construction.Queries
{
    public static class SubmissionScopeExtension
    {
        // Văn bản thuộc các cặp (dự án, loại văn bản): null = mọi cặp; nhiều cặp thì lọc theo dự án trước (dùng chỉ mục) rồi khớp đúng cặp
        public static IQueryable<Submission> ScopePairs(this IQueryable<Submission> submissions, List<SubmissionPairDto>? pairs)
        {
            if (pairs == null)
            {
                return submissions;
            }
            if (pairs.Count == 1)
            {
                var pair = pairs[0];
                return submissions.Where(s => s.ProjectId == pair.ProjectId && s.DocumentTypeId == pair.DocumentTypeId);
            }

            var projectIds = pairs.Select(p => p.ProjectId).Distinct().ToList();
            var pairKeys = pairs.Select(p => $"{p.ProjectId}{SubmissionConst.PAIR_KEY_SEPARATOR}{p.DocumentTypeId}").Distinct().ToList();
            return submissions.Where(s => projectIds.Contains(s.ProjectId)
                && pairKeys.Contains(s.ProjectId.ToString() + SubmissionConst.PAIR_KEY_SEPARATOR + s.DocumentTypeId.ToString()));
        }
    }
}
