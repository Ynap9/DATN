import { distinctUntilChanged, EMPTY, interval, map, Observable, switchMap } from 'rxjs';
import { REALTIME_POLL_INTERVAL_MS, REALTIME_STATUS, RealtimeStatus } from '@/shared/constants/realtime.constants';

// Phát mỗi REALTIME_POLL_INTERVAL_MS khi hub không connected, im khi connected. Chỉ theo cờ connected vì lúc mất kết nối trạng thái
// đổi qua lại giữa reconnecting và disconnected mỗi lần thử lại; đặt lại hẹn giờ theo từng lần đổi thì mốc không bao giờ tới
export function pollWhileDisconnected(status$: Observable<RealtimeStatus>): Observable<number> {
    return status$.pipe(
        map((status) => status === REALTIME_STATUS.CONNECTED),
        distinctUntilChanged(),
        switchMap((isConnected) => (isConnected ? EMPTY : interval(REALTIME_POLL_INTERVAL_MS))),
    );
}
