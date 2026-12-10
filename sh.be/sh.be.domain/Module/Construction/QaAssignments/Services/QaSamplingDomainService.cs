namespace sh.be.domain.Module.Construction.QaAssignments.Services
{
    // Cỡ mẫu, ngưỡng trượt và bốc mẫu ngẫu nhiên đơn giản của phiếu chấm mẫu (hàm thuần)
    public static class QaSamplingDomainService
    {
        // Số mẫu = làm tròn lên phần trăm số văn bản, tối thiểu 1, tối đa số văn bản
        public static int CalculateSampleSize(int documentCount, decimal samplePercent)
        {
            if (documentCount <= 0)
            {
                return 0;
            }
            var sampleSize = (int)Math.Ceiling(documentCount * samplePercent / 100);
            return Math.Clamp(sampleSize, 1, documentCount);
        }

        // Số mẫu sai làm trượt = làm tròn lên phần trăm số mẫu, tối thiểu 1 (sai bằng ngưỡng là trượt); MaxFailed = ngưỡng − 1
        public static int CalculateFailThreshold(int sampleSize, decimal thresholdPercent)
        {
            return Math.Max(1, (int)Math.Ceiling(sampleSize * thresholdPercent / 100));
        }

        // Fisher-Yates trên danh sách Id tăng dần với seed cố định: cùng đầu vào cùng seed thì cùng mẫu; trả Id tăng dần
        public static List<int> SelectSimpleRandom(List<int> submissionIds, int sampleSize, int seed)
        {
            var ids = submissionIds.Distinct().Order().ToList();
            var random = new Random(seed);
            var count = Math.Min(sampleSize, ids.Count);
            for (var index = 0; index < count; index++)
            {
                var swapIndex = random.Next(index, ids.Count);
                (ids[index], ids[swapIndex]) = (ids[swapIndex], ids[index]);
            }
            return ids.Take(count).Order().ToList();
        }
    }
}
