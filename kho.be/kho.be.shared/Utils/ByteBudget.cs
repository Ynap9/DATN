namespace kho.be.shared.Utils
{
    // Ngân sách RAM theo byte cho các file đang ký song song, cấp theo thứ tự đến
    public class ByteBudget
    {
        private readonly object _lock = new();
        private readonly Queue<(long Bytes, TaskCompletionSource Granted)> _waiters = new();
        private readonly long _capacity;
        private long _available;

        public ByteBudget(long capacity)
        {
            _capacity = capacity;
            _available = capacity;
        }

        // Cấp byte theo thứ tự đến; yêu cầu lớn hơn cả ngân sách thì cấp đúng ngân sách để file lớn vẫn chạy được khi không còn file nào đang bay
        public async Task<long> AcquireAsync(long bytes, CancellationToken cancellationToken)
        {
            var granted = Math.Min(bytes, _capacity);
            Task waiting;
            lock (_lock)
            {
                if (_waiters.Count == 0 && _available >= granted)
                {
                    _available -= granted;
                    return granted;
                }
                var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _waiters.Enqueue((granted, source));
                waiting = source.Task;
            }
            await waiting.WaitAsync(cancellationToken);
            return granted;
        }

        // Trả byte đã cấp và đánh thức các yêu cầu đang chờ theo thứ tự
        public void Release(long bytes)
        {
            lock (_lock)
            {
                _available += bytes;
                while (_waiters.TryPeek(out var waiter) && waiter.Bytes <= _available)
                {
                    _available -= waiter.Bytes;
                    _waiters.Dequeue().Granted.SetResult();
                }
            }
        }
    }
}
