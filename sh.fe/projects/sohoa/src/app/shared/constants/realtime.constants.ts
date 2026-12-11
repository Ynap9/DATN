// Đường dẫn hub thông báo: khớp SignalRConst.HUB_PATH của BE
export const REALTIME_HUB_PATH = '/hubs/notification';

// Lịch tự nối lại của SignalR (ms); hết lượt thì thử lại đều mỗi REALTIME_RETRY_INTERVAL_MS tới khi được
export const REALTIME_RECONNECT_DELAYS_MS = [0, 2000, 5000, 10000];
export const REALTIME_RETRY_INTERVAL_MS = 5000;

// Chu kỳ hỏi lại REST khi hub không connected (tin phát lúc mất kết nối không tới); connected thì không hỏi định kỳ
export const REALTIME_POLL_INTERVAL_MS = 30000;

export const REALTIME_STATUS = {
    CONNECTED: 'connected',
    RECONNECTING: 'reconnecting',
    DISCONNECTED: 'disconnected',
} as const;

export type RealtimeStatus = (typeof REALTIME_STATUS)[keyof typeof REALTIME_STATUS];

// Tên sự kiện hub: khớp SignalRConst.EVENT_* của BE
export const REALTIME_EVENT = {
    NOTIFICATION_CREATED: 'NotificationCreated',
    NOTIFICATION_READ: 'NotificationRead',
    BACKGROUND_TASK_UPDATED: 'BackgroundTaskUpdated',
    PAIR_IMPORT_CHANGED: 'PairImportChanged',
} as const;
