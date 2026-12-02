import { Component, DestroyRef, effect, inject, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ShCalendarComponent, ShSelectComponent } from '@sh/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { SelectButtonModule } from 'primeng/selectbutton';
import { finalize, merge, Subscription } from 'rxjs';
import { NotificationActionService } from '@/core/notification/notification-action.service';
import { NotificationStore } from '@/core/notification/notification.store';
import { INotification } from '@/models/notification.model';
import { IProjectDropdown } from '@/models/project.model';
import { NotificationService } from '@/services/notification.service';
import { ProjectService } from '@/services/project.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import {
    NOTIFICATION_DEFAULT_ICON,
    NOTIFICATION_GROUPS,
    NOTIFICATION_ICONS,
    NOTIFICATION_PAGE_SIZE,
    NOTIFICATION_READ_FILTER,
    NotificationGroup,
    NotificationReadFilter,
} from '@/shared/constants/notification.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SharedImports } from '@/shared/import.shared';
import { IColumn, ITableEvent } from '@/shared/models/data-table.models';
import { NotificationTitleCellComponent } from './notification-title-cell/notification-title-cell.component';

const NOTIFICATION_ACTIONS = {
    OPEN: 'open',
    VIEW: 'view',
} as const;

type NotificationRow = INotification & { groupLabel: string; pairText: string };

// Mọi thông báo của người đang đăng nhập, lọc + phân trang server; số chưa đọc đổi (đọc / tin mới ở bất kỳ đâu) thì nạp lại
@Component({
    selector: 'app-notification-list',
    imports: [SharedImports, DataTable, PageHeader, ShSelectComponent, ShCalendarComponent, SelectButtonModule],
    templateUrl: './notification-list.component.html',
})
export class NotificationListComponent extends BaseComponent {
    private readonly _notificationService = inject(NotificationService);
    private readonly _notificationActionService = inject(NotificationActionService);
    private readonly _projectService = inject(ProjectService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    readonly notificationStore = inject(NotificationStore);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Thông báo' }];
    readonly groups = NOTIFICATION_GROUPS;
    readonly readFilters = [
        { label: 'Tất cả', value: NOTIFICATION_READ_FILTER.ALL },
        { label: 'Chưa đọc', value: NOTIFICATION_READ_FILTER.UNREAD },
    ];
    readonly unreadFilter = NOTIFICATION_READ_FILTER.UNREAD;
    readonly canViewProjects = this._sharedService.isGranted(PermissionConstants.FUNCTION_PROJECT_VIEW);

    readFilter = new FormControl<NotificationReadFilter>(NOTIFICATION_READ_FILTER.ALL, { nonNullable: true });
    group = new FormControl<NotificationGroup | null>(null);
    projectId = new FormControl<number | null>(null);
    fromDate = new FormControl<string | null>(null);
    toDate = new FormControl<string | null>(null);
    projects: IProjectDropdown[] = [];
    notifications: NotificationRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = NOTIFICATION_PAGE_SIZE;
    override totalRecords = 0;
    private _loadSubscription?: Subscription;

    readonly columns: IColumn<NotificationRow>[] = [
        { header: 'Thông báo', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: NotificationTitleCellComponent },
        {
            header: 'Loại',
            field: 'groupLabel',
            cellViewType: CellViewTypes.STATUS,
            headerContainerStyle: 'width: 140px',
            statusSeverity: (row) => (NOTIFICATION_ICONS[row.type] ?? NOTIFICATION_DEFAULT_ICON).severity,
        },
        { header: 'Dự án', field: 'pairText' },
        {
            header: 'Thời gian',
            field: 'createdDate',
            cellViewType: CellViewTypes.DATE,
            dateFormat: 'HH:mm dd/MM/yyyy',
            headerContainerStyle: 'width: 160px',
        },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 100px; text-align: center',
            actions: [
                {
                    type: NOTIFICATION_ACTIONS.OPEN,
                    label: 'Mở',
                    icon: 'pi pi-external-link',
                    visible: (row: INotification) => this._notificationActionService.canOpen(row),
                },
                {
                    type: NOTIFICATION_ACTIONS.VIEW,
                    label: 'Xem chi tiết',
                    icon: 'pi pi-eye',
                    visible: (row: INotification) => this._notificationActionService.hasTaskDetail(row),
                },
            ],
        },
    ];

    constructor() {
        super();
        // Lần đầu + mỗi khi số chưa đọc đổi: dòng đã đọc / tin mới phản ánh ngay, không cần F5
        effect(() => {
            this.notificationStore.unreadCount();
            untracked(() => this.load());
        });
    }

    override ngOnInit(): void {
        if (this.canViewProjects) this.loadProjects();
        merge(
            this.readFilter.valueChanges,
            this.group.valueChanges,
            this.projectId.valueChanges,
            this.fromDate.valueChanges,
            this.toDate.valueChanges,
        )
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
    }

    load() {
        const types = this.groups.find((item) => item.key === this.group.value)?.types;
        // Huỷ lượt nạp đang chạy: lượt cũ trả về sau không được đè kết quả lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._notificationService
            .findMyPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                isRead: this.readFilter.value === NOTIFICATION_READ_FILTER.UNREAD ? false : undefined,
                types,
                projectId: this.projectId.value ?? undefined,
                fromDate: this.fromDate.value ?? undefined,
                toDate: this.toDate.value ?? undefined,
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.notifications = res.data.items.map((notification) => ({
                        ...notification,
                        groupLabel: this.groups.find((item) => item.types.includes(notification.type))?.label ?? notification.type,
                        pairText: [notification.projectName, notification.documentTypeName].filter(Boolean).join(' · '),
                    }));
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

    // Mở / Xem chi tiết: đánh dấu đã đọc (số chưa đọc đổi sẽ tự nạp lại bảng) rồi đi theo loại tin
    onAction(event: ITableEvent<NotificationRow>) {
        const notification = event.row!;
        if (!notification.isRead) this.notificationStore.markRead(notification.id);
        if (event.type === NOTIFICATION_ACTIONS.VIEW) {
            this._notificationActionService.runLink(notification);
        } else {
            this._notificationActionService.open(notification);
        }
    }

    markAllRead() {
        this.notificationStore.markAllRead();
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
