import { Injectable, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { environment } from '@env/environment';
import { Observable } from 'rxjs';
import {
    REALTIME_HUB_PATH,
    REALTIME_RECONNECT_DELAYS_MS,
    REALTIME_RETRY_INTERVAL_MS,
    REALTIME_STATUS,
    RealtimeStatus,
} from '@/shared/constants/realtime.constants';

type EventHandler = (payload: unknown) => void;

// Một kết nối hub cho cả app: mở khi vào khung đã đăng nhập, đóng khi rời (đăng xuất / hết phiên).
// Hub xác thực bằng cookie access token như API nên chỉ cần gửi kèm credentials.
@Injectable({ providedIn: 'root' })
export class RealtimeService {
    private readonly _status = signal<RealtimeStatus>(REALTIME_STATUS.DISCONNECTED);
    readonly status = this._status.asReadonly();

    private _connection: HubConnection | null = null;
    private _retryTimer: ReturnType<typeof setTimeout> | undefined;
    // Người nghe giữ theo tên sự kiện để gắn lại khi kết nối được tạo mới
    private readonly _handlers = new Map<string, Set<EventHandler>>();

    // Mở kết nối nếu chưa có; lỗi không ném ra mà chuyển sang thử lại định kỳ
    start() {
        if (this._connection) return;
        const connection = new HubConnectionBuilder()
            .withUrl(environment.baseUrl + REALTIME_HUB_PATH, { withCredentials: true })
            .withAutomaticReconnect(REALTIME_RECONNECT_DELAYS_MS)
            .build();
        this._handlers.forEach((_, event) => this.bindEvent(connection, event));
        connection.onreconnecting(() => this._status.set(REALTIME_STATUS.RECONNECTING));
        connection.onreconnected(() => this._status.set(REALTIME_STATUS.CONNECTED));
        // Tự nối lại hết lượt (hoặc server đóng): còn là kết nối hiện tại thì thử lại đều
        connection.onclose(() => {
            if (connection !== this._connection) return;
            this._status.set(REALTIME_STATUS.DISCONNECTED);
            this.scheduleRetry();
        });
        this._connection = connection;
        this.connect();
    }

    // Đóng kết nối và bỏ lịch thử lại; người nghe giữ nguyên cho lần start sau
    stop() {
        clearTimeout(this._retryTimer);
        const connection = this._connection;
        this._connection = null;
        this._status.set(REALTIME_STATUS.DISCONNECTED);
        connection?.stop();
    }

    // Nghe một sự kiện hub; huỷ subscribe là bỏ nghe
    on<T>(event: string): Observable<T> {
        return new Observable<T>((subscriber) => {
            const handler: EventHandler = (payload) => subscriber.next(payload as T);
            if (!this._handlers.has(event)) {
                this._handlers.set(event, new Set());
                if (this._connection) this.bindEvent(this._connection, event);
            }
            this._handlers.get(event)!.add(handler);
            return () => this._handlers.get(event)?.delete(handler);
        });
    }

    private connect() {
        const connection = this._connection;
        if (!connection) return;
        this._status.set(REALTIME_STATUS.RECONNECTING);
        connection
            .start()
            .then(() => {
                if (connection === this._connection) this._status.set(REALTIME_STATUS.CONNECTED);
            })
            .catch(() => {
                if (connection !== this._connection) return;
                this._status.set(REALTIME_STATUS.DISCONNECTED);
                this.scheduleRetry();
            });
    }

    private scheduleRetry() {
        clearTimeout(this._retryTimer);
        this._retryTimer = setTimeout(() => this.connect(), REALTIME_RETRY_INTERVAL_MS);
    }

    private bindEvent(connection: HubConnection, event: string) {
        connection.on(event, (payload: unknown) => this._handlers.get(event)?.forEach((handler) => handler(payload)));
    }
}
