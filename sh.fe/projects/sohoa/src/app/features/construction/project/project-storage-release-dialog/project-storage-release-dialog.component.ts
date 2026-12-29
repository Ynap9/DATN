import { Component, DestroyRef, inject, input, model, OnChanges, output, SimpleChanges } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { DialogModule } from 'primeng/dialog';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { filter, finalize, Subscription } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IViewProjectStorageReleasePreview } from '@/models/project.model';
import { ProjectService } from '@/services/project.service';
import { BaseComponent, SharedImports } from '@app/ui';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { formatNumber } from '@/shared/utils/number-format';
import { newRequestId } from '@/shared/utils/request-id';

interface IPreviewRow {
    label: string;
    key: keyof Omit<IViewProjectStorageReleasePreview, 'runningBackgroundTaskId'>;
    // Dòng chính: số file sẽ xoá, tô đậm đỏ
    isMain?: boolean;
    // Ẩn dòng khi số = 0
    hideWhenZero?: boolean;
}

const PREVIEW_ROWS: IPreviewRow[] = [
    { label: 'File gốc sẽ xoá', key: 'releasableFiles', isMain: true },
    { label: 'Văn bản đã ký', key: 'signedDocuments' },
    { label: 'Văn bản chưa ký (giữ file)', key: 'unsignedDocuments' },
    { label: 'Link ngoài kho (bỏ qua)', key: 'externalLinkDocuments' },
    { label: 'File dùng chung với văn bản khác (bỏ qua)', key: 'sharedFiles' },
    { label: 'Đã giải phóng trước đó', key: 'alreadyReleasedFiles', hideWhenZero: true },
];

// Khớp tên: bỏ khoảng trắng hai đầu, không phân biệt hoa thường, giữ dấu tiếng Việt (như hộp xoá dự án)
function normalizeName(name: string) {
    return name.trim().toLowerCase();
}

// Giải phóng kho dự án Đã xong: xem trước số file, gõ lại tên dự án rồi mới tạo tác vụ nền (không hoàn tác)
@Component({
    selector: 'app-project-storage-release-dialog',
    imports: [SharedImports, DialogModule, MessageModule, SkeletonModule, RouterLink],
    templateUrl: './project-storage-release-dialog.component.html',
})
export class ProjectStorageReleaseDialogComponent extends BaseComponent implements OnChanges {
    private readonly _projectService = inject(ProjectService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _destroyRef = inject(DestroyRef);
    private _progressSubscription?: Subscription;
    // Sinh một lần mỗi lần mở hộp: bấm lại / mạng chập chờn không tạo tác vụ thứ hai
    private _requestId = '';

    projectId = input.required<number>();
    projectName = input.required<string>();
    visible = model(false);

    started = output<number>();

    readonly backgroundTaskUrl = BACKGROUND_TASK_URL;
    readonly formatNumber = formatNumber;

    preview: IViewProjectStorageReleasePreview | null = null;
    loadingPreview = false;
    typedName = '';
    starting = false;
    // Câu tiến độ của tác vụ đang chạy, lấy từ sự kiện trong lúc hộp mở
    runningProgressText: string | null = null;

    get rows() {
        return this.preview ? PREVIEW_ROWS.filter((row) => !row.hideWhenZero || this.preview![row.key] > 0) : [];
    }

    get isNameMatched() {
        return normalizeName(this.typedName) === normalizeName(this.projectName());
    }

    get canStart() {
        return !!this.preview && this.preview.releasableFiles > 0 && this.preview.runningBackgroundTaskId === null && this.isNameMatched;
    }

    // Nạp theo visible thay vì (onShow): PrimeNG phát onShow ngoài zone nên dữ liệu về mà hộp không vẽ lại
    ngOnChanges(changes: SimpleChanges) {
        if (changes['visible'] && this.visible()) this.loadPreview();
    }

    loadPreview() {
        this._requestId = newRequestId();
        this.loadingPreview = true;
        this._projectService
            .getStorageReleasePreview(this.projectId())
            .pipe(
                finalize(() => (this.loadingPreview = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.close();
                    return;
                }
                this.preview = res.data;
                if (res.data.runningBackgroundTaskId !== null) this.listenProgress(res.data.runningBackgroundTaskId);
            });
    }

    reset() {
        this._progressSubscription?.unsubscribe();
        this.preview = null;
        this.typedName = '';
        this.runningProgressText = null;
    }

    close() {
        this.visible.set(false);
    }

    confirm() {
        if (!this.canStart || this.starting) return;

        this.starting = true;
        this._projectService
            .startStorageRelease(this.projectId(), { requestId: this._requestId })
            .pipe(
                finalize(() => (this.starting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                // Lỗi (370 / 211 / 212…) hiện câu BE qua toast chung, giữ hộp
                if (!this.isResponseSucceed(res)) return;
                this.messageSuccess(`Đã bắt đầu giải phóng kho (tác vụ #${res.data.backgroundTaskId})`);
                this.started.emit(res.data.backgroundTaskId);
                this.close();
            });
    }

    private listenProgress(taskId: number) {
        this._progressSubscription?.unsubscribe();
        this._progressSubscription = this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(
                filter((event) => event.id === taskId),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((event) => (this.runningProgressText = event.progressText));
    }
}
