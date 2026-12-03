import { formatDate } from '@angular/common';
import { Component, DestroyRef, effect, inject, LOCALE_ID, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ShCalendarComponent, ShSelectComponent } from '@sh/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { finalize, merge, Subscription } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTask, IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IProjectDropdown } from '@/models/project.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { ProjectService } from '@/services/project.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { openBackgroundTaskDetail } from '@/shared/components/background-task-detail-dialog/background-task-detail-dialog.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { AuthConstants } from '@/shared/constants/auth.constants';
import {
    BACKGROUND_TASK_KINDS,
    BACKGROUND_TASK_PAGE_SIZE,
    BACKGROUND_TASK_STATUS,
    BACKGROUND_TASK_STATUSES,
} from '@/shared/constants/background-task.constants';
import { CellViewTypes, TableEventTypes } from '@/shared/constants/data-table.constants';
import { REALTIME_EVENT, REALTIME_STATUS } from '@/shared/constants/realtime.constants';
import { SharedImports } from '@/shared/import.shared';
import { IColumn, ITableEvent } from '@/shared/models/data-table.models';
import { getBackgroundTaskStatus } from '@/shared/utils/background-task-status';

const DAY_MS = 24 * 60 * 60 * 1000;
const DATE_VALUE_FORMAT = 'yyyy-MM-dd';

type BackgroundTaskRow = IBackgroundTask & {
    pairText: string;
    creatorText: string;
    statusLabel: string;
    startText: string;
    durationText: string;
    detailText: string;
};

// Tác vụ nền trong phạm vi người xem (Admin mọi tác vụ, Leader dự án được phân), lọc + phân trang server.
// BackgroundTaskUpdated đổi dòng tại chỗ hoặc chèn tác vụ mới lên đầu trang 1; mỗi lần nối lại nạp lại trang đang xem.
@Component({
    selector: 'app-background-task-list',
    imports: [SharedImports, DataTable, PageHeader, ShSelectComponent, ShCalendarComponent],
    templateUrl: './background-task-list.component.html',
})
export class BackgroundTaskListComponent extends BaseComponent {
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _projectService = inject(ProjectService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Hệ thống' }, { label: 'Tiến độ xử lý' }];
    readonly kinds = BACKGROUND_TASK_KINDS;
    readonly statuses = BACKGROUND_TASK_STATUSES;
    readonly isAdmin = this._sharedService.isSuperAdmin() || this._sharedService.roles.includes(AuthConstants.ADMIN_ROLE);

    kind = new FormControl<string | null>(null);
    status = new FormControl<number | null>(null);
    projectId = new FormControl<number | null>(null);
    fromDate = new FormControl<string | null>(formatDate(Date.now() - DAY_MS, DATE_VALUE_FORMAT, this._locale));
    toDate = new FormControl<string | null>(formatDate(Date.now(), DATE_VALUE_FORMAT, this._locale));
    projects: IProjectDropdown[] = [];
    tasks: BackgroundTaskRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = BACKGROUND_TASK_PAGE_SIZE;
    override totalRecords = 0;
    private _loadSubscription?: Subscription;
    private _hasConnected = false;

    readonly columns: IColumn<BackgroundTaskRow>[] = [
        { header: 'Tác vụ', field: 'title' },
        { header: 'Dự án · Metadata', field: 'pairText' },
        { header: 'Người tạo', field: 'creatorText' },
        {
            header: 'Trạng thái',
            field: 'statusLabel',
            cellViewType: CellViewTypes.STATUS,
            headerContainerStyle: 'width: 170px',
            statusSeverity: (row) => getBackgroundTaskStatus(row).severity,
        },
        {
            header: 'Tiến độ',
            field: 'progress',
            cellViewType: CellViewTypes.PROGRESS,
            headerContainerStyle: 'width: 170px',
            progressTooltip: (row) => row.progressText ?? '',
            progressTone: (row) =>
                row.status === BACKGROUND_TASK_STATUS.FAILED ? 'red' : row.status === BACKGROUND_TASK_STATUS.RETRYING ? 'amber' : null,
        },
        { header: 'Bắt đầu', field: 'startText', cellStyle: 'white-space: nowrap' },
        { header: 'Thời lượng', field: 'durationText', cellStyle: 'white-space: nowrap' },
        { header: '', key: 'detail', field: 'detailText', clickable: true, headerContainerStyle: 'width: 90px' },
    ];

    constructor() {
        super();
        // Lần kết nối đầu đã có lượt nạp của ngOnInit; các lần sau là nối lại sau mất mạng, tin lúc mất mạng không tới nên nạp lại
        effect(() => {
            if (this._realtimeService.status() !== REALTIME_STATUS.CONNECTED) return;
            untracked(() => {
                if (this._hasConnected) this.load();
                this._hasConnected = true;
            });
        });
    }

    override ngOnInit(): void {
        this.loadProjects();
        merge(this.kind.valueChanges, this.status.valueChanges, this.projectId.valueChanges, this.fromDate.valueChanges, this.toDate.valueChanges)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((event) => this.onTaskUpdated(event));
        this.load();
    }

    load() {
        // Huỷ lượt nạp đang chạy: lượt cũ trả về sau không được đè kết quả lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._backgroundTaskService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                ...(this.kind.value ? { kind: this.kind.value } : {}),
                ...(this.status.value !== null ? { status: this.status.value } : {}),
                ...(this.projectId.value ? { projectId: this.projectId.value } : {}),
                ...(this.fromDate.value ? { fromDate: this.fromDate.value } : {}),
                ...(this.toDate.value ? { toDate: this.toDate.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.tasks = res.data.items.map((task) => this.toRow(task));
                    this.totalRecords = res.data.totalItems;
                }
            });
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<BackgroundTaskRow>) {
        if (event.type === TableEventTypes.CELL_CLICK && event.row) {
            openBackgroundTaskDetail(this._dialogService, event.row.id, false);
        }
    }

    // Cùng trạng thái chỉ đổi tiến độ tại chỗ; tác vụ mới hoặc đổi trạng thái thì nạp lại dòng (cần giờ kết thúc, câu lỗi, tên)
    private onTaskUpdated(event: IBackgroundTaskUpdatedEvent) {
        const index = this.tasks.findIndex((task) => task.id === event.id);
        if (index >= 0 && this.tasks[index].status === event.status) {
            const task = { ...this.tasks[index], progress: event.progress, progressText: event.progressText };
            this.tasks = this.tasks.map((row, rowIndex) => (rowIndex === index ? this.toRow(task) : row));
            return;
        }
        if (index < 0 && this.pageNumber !== this.START_PAGE_NUMBER) return;

        this._backgroundTaskService
            .findById(event.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (res.status !== 1) return;
                const row = this.toRow(res.data);
                if (this.tasks.some((task) => task.id === row.id)) {
                    this.tasks = this.tasks.map((task) => (task.id === row.id ? row : task));
                    return;
                }
                const createdDay = row.createdDate.slice(0, DATE_VALUE_FORMAT.length);
                const isMatched =
                    (!this.kind.value || row.kind === this.kind.value) &&
                    (this.status.value === null || row.status === this.status.value) &&
                    (!this.projectId.value || row.projectId === this.projectId.value) &&
                    (!this.fromDate.value || createdDay >= this.fromDate.value) &&
                    (!this.toDate.value || createdDay <= this.toDate.value);
                if (!isMatched) return;
                this.tasks = [row, ...this.tasks].slice(0, this.pageSize);
                this.totalRecords++;
            });
    }

    // Chữ hiển thị của một dòng: "Hôm qua HH:mm" cho ngày hôm trước, thời lượng đang chạy tính tới bây giờ
    private toRow(task: IBackgroundTask): BackgroundTaskRow {
        const started = new Date(task.startedDate ?? task.createdDate);
        const startDay = new Date(started).setHours(0, 0, 0, 0);
        const dayDiff = Math.round((new Date().setHours(0, 0, 0, 0) - startDay) / DAY_MS);
        const time = formatDate(started, 'HH:mm', this._locale);
        const startText = dayDiff === 0 ? time : dayDiff === 1 ? `Hôm qua ${time}` : formatDate(started, 'dd/MM HH:mm', this._locale);

        let durationText = '—';
        if (task.startedDate) {
            const seconds = Math.max(0, Math.round(((task.finishedDate ? new Date(task.finishedDate).getTime() : Date.now()) - started.getTime()) / 1000));
            const minutes = Math.floor(seconds / 60);
            durationText =
                seconds < 60 ? `${seconds} giây` : minutes < 60 ? `${minutes} phút` : `${Math.floor(minutes / 60)} giờ ${minutes % 60} phút`;
        }

        return {
            ...task,
            pairText: [task.projectName, task.documentTypeName].filter(Boolean).join(' · ') || '—',
            creatorText: !this.isAdmin && task.createdByUserId === this._sharedService.currentUser?.id ? 'Bạn' : (task.createdByFullName ?? '—'),
            statusLabel: getBackgroundTaskStatus(task).label,
            startText,
            durationText,
            detailText: 'Chi tiết',
        };
    }

    private loadProjects() {
        this._projectService
            .findDropdown()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.projects = res.data;
            });
    }
}
