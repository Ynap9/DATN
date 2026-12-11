import { signal } from '@angular/core';
import { discardPeriodicTasks, fakeAsync, TestBed, tick } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IImportRunning, IPairImportChangedEvent } from '@/models/submission.model';
import { SubmissionService } from '@/services/submission.service';
import { REALTIME_EVENT, REALTIME_POLL_INTERVAL_MS, REALTIME_STATUS, RealtimeStatus } from '@/shared/constants/realtime.constants';
import { IPairImportProgress, PairImportStore } from './pair-import.store';

describe('PairImportStore', () => {
    const status = signal<RealtimeStatus>(REALTIME_STATUS.CONNECTED);
    let pairEvents: Subject<IPairImportChangedEvent>;
    let taskEvents: Subject<IBackgroundTaskUpdatedEvent>;
    let findImportRunning: jasmine.Spy;
    let store: PairImportStore;
    let values: (IPairImportProgress | null)[];

    const running = (data: Partial<IImportRunning>, apiStatus = 1) =>
        of({ status: apiStatus, data: { isRunning: true, taskId: 7, startedDate: null, progress: 30, ...data } });

    beforeEach(() => {
        status.set(REALTIME_STATUS.CONNECTED);
        pairEvents = new Subject();
        taskEvents = new Subject();
        findImportRunning = jasmine.createSpy('findImportRunning').and.returnValue(running({}));
        const subjects: Record<string, Subject<unknown>> = {
            [REALTIME_EVENT.PAIR_IMPORT_CHANGED]: pairEvents as Subject<unknown>,
            [REALTIME_EVENT.BACKGROUND_TASK_UPDATED]: taskEvents as Subject<unknown>,
        };
        TestBed.configureTestingModule({
            providers: [
                { provide: RealtimeService, useValue: { status, on: (event: string) => subjects[event].asObservable() } },
                { provide: SubmissionService, useValue: { findImportRunning } },
            ],
        });
        store = TestBed.inject(PairImportStore);
        values = [];
    });

    const watch = (projectId = 1, documentTypeId = 2) => {
        const subscription = store.watch(projectId, documentTypeId).subscribe((value) => values.push(value));
        TestBed.tick();
        return subscription;
    };

    it('lần theo dõi đầu hỏi REST và phát tiến độ khi cặp đang import', () => {
        watch();
        expect(findImportRunning).toHaveBeenCalledOnceWith(1, 2);
        expect(values.at(-1)).toEqual({ taskId: 7, progress: 30 });
    });

    it('REST báo không chạy hoặc lỗi 303 (không thuộc cặp) thì null', () => {
        findImportRunning.and.returnValue(running({}, 0));
        watch();
        expect(values.at(-1)).toBeNull();
    });

    it('lỗi mạng giữ trạng thái cũ, không làm hỏng theo dõi', () => {
        findImportRunning.and.returnValue(throwError(() => new Error('mạng')));
        watch();
        pairEvents.next({ projectId: 1, documentTypeId: 2, isRunning: true, taskId: 9, finishedDate: null });
        expect(values.at(-1)).toEqual({ taskId: 9, progress: 0 });
    });

    it('PairImportChanged thêm / bỏ cặp đang theo dõi, bỏ qua cặp khác', () => {
        findImportRunning.and.returnValue(running({ isRunning: false, taskId: null, progress: null }));
        watch();
        pairEvents.next({ projectId: 1, documentTypeId: 3, isRunning: true, taskId: 5, finishedDate: null });
        expect(values.at(-1)).toBeNull();
        pairEvents.next({ projectId: 1, documentTypeId: 2, isRunning: true, taskId: 5, finishedDate: null });
        expect(values.at(-1)).toEqual({ taskId: 5, progress: 0 });
        pairEvents.next({ projectId: 1, documentTypeId: 2, isRunning: false, taskId: 5, finishedDate: '2026-12-03T10:00:00' });
        expect(values.at(-1)).toBeNull();
    });

    it('BackgroundTaskUpdated cùng taskId cập nhật tiến độ, tác vụ khác thì không', () => {
        watch();
        taskEvents.next({ id: 8, kind: 'SUBMISSION_IMPORT', status: 1, progress: 90, progressText: null, projectId: 1, documentTypeId: 2 });
        expect(values.at(-1)).toEqual({ taskId: 7, progress: 30 });
        taskEvents.next({ id: 7, kind: 'SUBMISSION_IMPORT', status: 1, progress: 60, progressText: null, projectId: 1, documentTypeId: 2 });
        expect(values.at(-1)).toEqual({ taskId: 7, progress: 60 });
    });

    it('mỗi lần kết nối lại hỏi REST lại', () => {
        watch();
        status.set(REALTIME_STATUS.RECONNECTING);
        TestBed.tick();
        findImportRunning.and.returnValue(running({ isRunning: false, taskId: null, progress: null }));
        status.set(REALTIME_STATUS.CONNECTED);
        TestBed.tick();
        expect(findImportRunning).toHaveBeenCalledTimes(2);
        expect(values.at(-1)).toBeNull();
    });

    it('mất kết nối mà cặp đang import thì hỏi lại định kỳ, đổi qua lại reconnecting / disconnected không đặt lại hẹn giờ', fakeAsync(() => {
        watch();
        status.set(REALTIME_STATUS.RECONNECTING);
        TestBed.tick();
        tick(REALTIME_POLL_INTERVAL_MS / 2);
        status.set(REALTIME_STATUS.DISCONNECTED);
        TestBed.tick();
        findImportRunning.and.returnValue(running({ isRunning: false, taskId: null, progress: null }));
        tick(REALTIME_POLL_INTERVAL_MS / 2);
        expect(findImportRunning).toHaveBeenCalledTimes(2);
        expect(values.at(-1)).toBeNull();
        discardPeriodicTasks();
    }));

    it('mất kết nối mà cặp không import thì không hỏi định kỳ', fakeAsync(() => {
        findImportRunning.and.returnValue(running({ isRunning: false, taskId: null, progress: null }));
        watch();
        status.set(REALTIME_STATUS.DISCONNECTED);
        TestBed.tick();
        tick(REALTIME_POLL_INTERVAL_MS * 2);
        expect(findImportRunning).toHaveBeenCalledTimes(1);
        discardPeriodicTasks();
    }));

    it('hub connected thì không hỏi định kỳ', fakeAsync(() => {
        watch();
        tick(REALTIME_POLL_INTERVAL_MS * 2);
        expect(findImportRunning).toHaveBeenCalledTimes(1);
    }));

    it('huỷ theo dõi cuối cùng thì thôi nghe sự kiện, theo dõi khác của cùng cặp vẫn chạy', () => {
        const first = watch();
        const second = watch();
        first.unsubscribe();
        expect(pairEvents.observed).toBeTrue();
        second.unsubscribe();
        expect(pairEvents.observed).toBeFalse();
        expect(taskEvents.observed).toBeFalse();
    });
});
