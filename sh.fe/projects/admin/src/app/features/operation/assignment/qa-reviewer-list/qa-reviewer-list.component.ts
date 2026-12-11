import { Component, DestroyRef, effect, inject, input, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ShSelectComponent } from '@sh/ui';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, finalize, Subscription } from 'rxjs';
import { IQaReviewer } from '@/models/qa-assignment.model';
import { IViewProjectPair } from '@/models/project.model';
import { AssignmentService } from '@/services/assignment.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { ASSIGNMENT_MEMBER_PAGE_SIZE } from '@/shared/constants/assignment.constants';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { IColumn, ITableAction, ITableEvent } from '@/shared/models/data-table.models';
import { SharedImports } from '@/shared/import.shared';
import { IQaReviewerDialogData, QaReviewerDialogComponent } from '../qa-reviewer-dialog/qa-reviewer-dialog.component';

const SEARCH_DEBOUNCE_MS = 400;
const RIGHT_STYLE = 'text-align: right';
const CHANGE_QA_ACTION = 'changeQa';
const UNASSIGNED_FILTER = { ALL: 'all', UNASSIGNED: 'unassigned' } as const;
const UNASSIGNED_OPTIONS = [
    { value: UNASSIGNED_FILTER.ALL, label: 'Mọi người nhập' },
    { value: UNASSIGNED_FILTER.UNASSIGNED, label: 'Chưa phân QA' },
];

// Dòng bảng: DataTable chọn dòng theo khoá "id"
type QaReviewerRow = IQaReviewer & { id: string };

// Tab QA của Chia phiếu khi dự án chấm mẫu: mỗi người nhập do một QA chấm
@Component({
    selector: 'app-qa-reviewer-list',
    imports: [SharedImports, DataTable, ShSelectComponent, IconFieldModule, InputIconModule],
    templateUrl: './qa-reviewer-list.component.html',
})
export class QaReviewerListComponent extends BaseComponent {
    private readonly _assignmentService = inject(AssignmentService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    pair = input.required<IViewProjectPair>();
    // Dự án đóng với người xem: chỉ xem, khoá phân / đổi QA
    closedReason = input<string | null>(null);

    readonly pageSize = ASSIGNMENT_MEMBER_PAGE_SIZE;
    readonly unassignedOptions = UNASSIGNED_OPTIONS;
    readonly keyword = new FormControl('', { nonNullable: true });
    unassignedFilter: string = UNASSIGNED_FILTER.ALL;
    pageNumber = this.START_PAGE_NUMBER;
    rows: QaReviewerRow[] = [];
    selectedRows: QaReviewerRow[] = [];
    unassignedCount = 0;
    saving = false;

    private readonly _rowActions: ITableAction[] = [
        { type: CHANGE_QA_ACTION, label: 'Đổi QA', icon: 'pi pi-user-edit', disabledReason: () => this.closedReason() },
    ];

    readonly columns: IColumn<QaReviewerRow>[] = [
        { header: 'Tài khoản', field: 'userName' },
        { header: 'Họ tên', field: 'fullName' },
        {
            header: 'Trạng thái',
            key: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => (row.isActive ? { label: 'Đang làm', tone: 'green' } : { label: 'Đã tắt', tone: 'gray' }),
        },
        { header: 'Phiếu đang làm', field: 'heldTicketCount', headerContainerStyle: RIGHT_STYLE, cellStyle: RIGHT_STYLE },
        {
            header: 'QA chấm',
            key: 'qa',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: QaReviewerQaCellComponent,
        },
        {
            header: 'Thao tác',
            key: 'actions',
            cellViewType: CellViewTypes.ACTIONS,
            actions: this._rowActions,
            headerContainerStyle: 'width: 100px; text-align: center',
        },
    ];

    constructor() {
        super();
        // Đổi cặp thì về trang 1, bỏ chọn
        effect(() => {
            this.pair();
            untracked(() => {
                this.pageNumber = this.START_PAGE_NUMBER;
                this.selectedRows = [];
                this.load();
            });
        });
        this.keyword.valueChanges.pipe(debounceTime(SEARCH_DEBOUNCE_MS), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.reloadFirstPage());
    }

    get canChange() {
        return !this.closedReason();
    }

    // sh-select phát lại giá trị lúc khởi tạo nên so với giá trị đang lọc
    onUnassignedChange(value: string | null) {
        const filter = value || UNASSIGNED_FILTER.ALL;
        if (filter === this.unassignedFilter) return;
        this.unassignedFilter = filter;
        this.reloadFirstPage();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.selectedRows = [];
        this.load();
    }

    onAction(event: ITableEvent<QaReviewerRow>) {
        if (event.type === CHANGE_QA_ACTION) this.openAssign([event.row!]);
    }

    openAssign(reviewers: QaReviewerRow[]) {
        if (!this.canChange || !reviewers.length) return;
        const data: IQaReviewerDialogData = { pair: this.pair(), reviewers };
        this._dialogService
            .open(QaReviewerDialogComponent, { header: 'Phân QA', width: '30rem', modal: true, closable: true, data })
            ?.onClose.subscribe((changed) => changed && this.afterChange());
    }

    // Bỏ phân QA của người nhập đã chọn; phiếu chờ bốc mẫu của họ bị huỷ
    unassignSelected() {
        if (!this.canChange || !this.selectedRows.length || this.saving) return;
        const { projectId, documentTypeId } = this.pair();
        const message = `Bỏ phân QA của ${this.selectedRows.length} người nhập? Phiếu chờ bốc mẫu của họ sẽ bị huỷ.`;
        this.confirmAction({ header: 'Bỏ phân QA', message }, () => {
            this.saving = true;
            this._assignmentService
                .updateQaReviewers(projectId, documentTypeId, { dataUserIds: this.selectedRows.map((row) => row.dataUserId), qaUserId: null })
                .pipe(
                    finalize(() => (this.saving = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã bỏ phân QA')) this.afterChange();
                });
        });
    }

    private afterChange() {
        this.selectedRows = [];
        this.load();
    }

    private reloadFirstPage() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.selectedRows = [];
        this.load();
    }

    private load() {
        const { projectId, documentTypeId } = this.pair();
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._assignmentService
            .findQaReviewers(projectId, documentTypeId, {
                keyword: this.keyword.value.trim(),
                isUnassigned: this.unassignedFilter === UNASSIGNED_FILTER.UNASSIGNED ? true : undefined,
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((reviewer) => ({ ...reviewer, id: reviewer.dataUserId }));
                this.totalRecords = res.data.totalItems;
                this.unassignedCount = res.data.customData?.unassignedCount ?? 0;
            });
    }
}

// Ô QA chấm: tên QA, chưa phân thì tag xám
@Component({
    selector: 'app-qa-reviewer-qa-cell',
    template: `
        @if (row().qaUserId) {
            <span>{{ row().qaFullName || row().qaUserName }}@if (row().qaFullName && row().qaUserName) { ({{ row().qaUserName }})}</span>
        } @else {
            <span class="rounded-full bg-[var(--app-bg)] px-2.5 py-[3px] text-xs font-semibold text-[var(--app-muted)]">Chưa phân</span>
        }
    `,
})
export class QaReviewerQaCellComponent {
    row = input.required<QaReviewerRow>();
    rowIndex = input<number>();
    data = input<unknown>();
}
