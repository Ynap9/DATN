import { inject, Injectable } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { BehaviorSubject, catchError, distinctUntilChanged, EMPTY, filter, map, merge, Observable, Subscription, switchMap } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IPairImportChangedEvent } from '@/models/submission.model';
import { SubmissionService } from '@/services/submission.service';
import { REALTIME_EVENT, REALTIME_STATUS } from '@/shared/constants/realtime.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';

export interface IPairImportProgress {
    taskId: number;
    progress: number;
}

// Cặp dự án · loại văn bản đang import nền, chỉ giữ cặp đang có màn theo dõi. Nguồn chính là REST import/running (lần theo dõi đầu
// và mỗi lần nối lại, vì tin phát lúc mất mạng không tới; mất kết nối thì hỏi định kỳ cặp đang import); PairImportChanged thêm / bỏ cặp,
// BackgroundTaskUpdated cập nhật tiến độ.
@Injectable({ providedIn: 'root' })
export class PairImportStore {
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _submissionService = inject(SubmissionService);

    private readonly _status$ = toObservable(this._realtimeService.status);
    private readonly _running = new BehaviorSubject<Map<string, IPairImportProgress>>(new Map());
    // Số màn đang theo dõi mỗi cặp; hết người theo dõi thì bỏ cặp và thôi nghe sự kiện
    private readonly _watcherCounts = new Map<string, number>();
    private _eventSubscription: Subscription | null = null;

    // Theo dõi một cặp: phát tiến độ khi đang import, null khi không; huỷ subscribe là thôi theo dõi
    watch(projectId: number, documentTypeId: number): Observable<IPairImportProgress | null> {
        const key = this.toKey(projectId, documentTypeId);
        return new Observable<IPairImportProgress | null>((subscriber) => {
            this._watcherCounts.set(key, (this._watcherCounts.get(key) ?? 0) + 1);
            this._eventSubscription ??= this.listenEvents();

            const subscription = this._running
                .pipe(
                    map((running) => running.get(key) ?? null),
                    distinctUntilChanged((previous, current) => previous?.taskId === current?.taskId && previous?.progress === current?.progress),
                )
                .subscribe(subscriber);
            // Lần đầu luôn hỏi REST, sau đó hỏi lại mỗi lần kết nối lại và định kỳ khi mất kết nối mà cặp đang import;
            // lỗi (cả 303 không thuộc cặp) coi như không chạy, lỗi mạng giữ trạng thái cũ
            subscription.add(
                merge(
                    this._status$.pipe(filter((status, index) => index === 0 || status === REALTIME_STATUS.CONNECTED)),
                    pollWhileDisconnected(this._status$).pipe(filter(() => this._running.value.has(key))),
                )
                    .pipe(
                        switchMap(() => this._submissionService.findImportRunning(projectId, documentTypeId).pipe(catchError(() => EMPTY))),
                    )
                    .subscribe((res) => {
                        const isRunning = res.status === 1 && res.data.isRunning && res.data.taskId !== null;
                        this.setRunning(key, isRunning ? { taskId: res.data.taskId!, progress: res.data.progress ?? 0 } : null);
                    }),
            );

            return () => {
                subscription.unsubscribe();
                const count = (this._watcherCounts.get(key) ?? 1) - 1;
                if (count > 0) {
                    this._watcherCounts.set(key, count);
                    return;
                }
                this._watcherCounts.delete(key);
                this.setRunning(key, null);
                if (this._watcherCounts.size === 0) {
                    this._eventSubscription?.unsubscribe();
                    this._eventSubscription = null;
                }
            };
        });
    }

    // Nghe 2 sự kiện cho các cặp đang theo dõi; cặp khác bỏ qua
    private listenEvents() {
        const subscription = this._realtimeService.on<IPairImportChangedEvent>(REALTIME_EVENT.PAIR_IMPORT_CHANGED).subscribe((event) => {
            const key = this.toKey(event.projectId, event.documentTypeId);
            if (!this._watcherCounts.has(key)) return;
            const current = this._running.value.get(key);
            this.setRunning(key, event.isRunning ? { taskId: event.taskId, progress: current?.taskId === event.taskId ? current.progress : 0 } : null);
        });
        subscription.add(
            this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).subscribe((event) => {
                if (event.projectId === null || event.documentTypeId === null) return;
                const key = this.toKey(event.projectId, event.documentTypeId);
                const current = this._running.value.get(key);
                if (current?.taskId === event.id) this.setRunning(key, { taskId: current.taskId, progress: event.progress });
            }),
        );
        return subscription;
    }

    private setRunning(key: string, value: IPairImportProgress | null) {
        const running = new Map(this._running.value);
        if (value) {
            running.set(key, value);
        } else if (!running.delete(key)) {
            return;
        }
        this._running.next(running);
    }

    private toKey(projectId: number, documentTypeId: number) {
        return `${projectId}:${documentTypeId}`;
    }
}
