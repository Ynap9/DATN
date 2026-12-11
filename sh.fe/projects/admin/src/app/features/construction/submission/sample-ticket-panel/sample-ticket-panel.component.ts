import { Component, computed, DestroyRef, effect, inject, input, output, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { PaginatorState } from 'primeng/paginator';
import { finalize, Subscription } from 'rxjs';
import { IQaSampleTicket } from '@/models/qa-assignment.model';
import { QaAssignmentService } from '@/services/qa-assignment.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { PROJECT_STATUS } from '@/shared/constants/project.constants';
import { QA_TICKET_MODE, QA_TICKET_OPEN_STATUSES, QA_TICKET_STATUS, QA_TICKET_STATUS_BADGE } from '@/shared/constants/qa-assignment.constants';
import { IColumn, ITableAction, ITableEvent } from '@/shared/models/data-table.models';
import { SharedImports } from '@/shared/import.shared';
import { formatNumber } from '@/shared/utils/number-format';

const PAGE_SIZE = 10;
const RIGHT_STYLE = 'text-align: right';
const TICKET_ACTIONS = { SAMPLE: 'sample', REVIEW: 'review', VIEW: 'view' } as const;

// Dòng bảng: chữ hiển thị tính sẵn từ phiếu
type SampleTicketRow = IQaSampleTicket & {
    ticketLabel: string;
    entryUserLabel: string;
    documentCountText: string;
    sampleText: string;
    progressText: string;
    roundText: string;
};

// Mở danh sách văn bản theo phiếu: isSample = true chỉ các mẫu cần chấm
export interface ISampleTicketOpenEvent {
    ticketId: number;
    isSample: boolean;
}

// Khối "Phiếu chấm mẫu" trên danh sách văn bản (chế độ QA) của dự án chấm mẫu: bốc mẫu, mở mẫu để chấm, xem văn bản của phiếu
@Component({
    selector: 'app-sample-ticket-panel',
    imports: [SharedImports, DataTable],
    templateUrl: './sample-ticket-panel.component.html',
})
export class SampleTicketPanelComponent extends BaseComponent {
    private readonly _qaAssignmentService = inject(QaAssignmentService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _isAdmin = this._sharedService.isAdmin();
    private _loadSubscription?: Subscription;

    projectId = input.required<number>();
    documentTypeId = input.required<number>();
    projectStatus = input.required<number>();
    // Đổi số này để khối tải lại (nút Làm mới của trang)
    reloadToken = input(0);

    openTicket = output<ISampleTicketOpenEvent>();

    readonly pageSize = PAGE_SIZE;
    // BE chặn bốc / chấm mẫu với mọi người khi dự án không Đang triển khai (316 / 323 / 341 / 371)
    readonly isProjectDoing = computed(() => this.projectStatus() === PROJECT_STATUS.DOING);
    collapsed = false;
    showPassed = false;
    sampling = false;
    pageNumber = this.START_PAGE_NUMBER;
    tickets: SampleTicketRow[] = [];

    // Bốc / chấm mẫu: QA của phiếu hoặc Admin (chấm hộ); người khác chỉ xem văn bản
    private readonly _rowActions: ITableAction[] = [
        { type: TICKET_ACTIONS.SAMPLE, label: 'Bốc mẫu', icon: 'pi pi-box', visible: (row: IQaSampleTicket) => this.canWork(row, QA_TICKET_STATUS.WAITING) },
        { type: TICKET_ACTIONS.REVIEW, label: 'Chấm mẫu', icon: 'pi pi-check-square', visible: (row: IQaSampleTicket) => this.canWork(row, QA_TICKET_STATUS.ACTIVE) },
        {
            type: TICKET_ACTIONS.VIEW,
            label: 'Xem văn bản',
            icon: 'pi pi-list',
            visible: (row: IQaSampleTicket) => !this.canWork(row, QA_TICKET_STATUS.WAITING) && !this.canWork(row, QA_TICKET_STATUS.ACTIVE),
        },
    ];

    readonly columns: IColumn<SampleTicketRow>[] = [
        { header: 'Phiếu', field: 'ticketLabel' },
        { header: 'Người nhập', field: 'entryUserLabel' },
        { header: 'Văn bản', field: 'documentCountText', headerContainerStyle: RIGHT_STYLE, cellStyle: RIGHT_STYLE },
        { header: 'Mẫu', field: 'sampleText' },
        { header: 'Tiến độ', field: 'progressText' },
        { header: 'Vòng', field: 'roundText', headerContainerStyle: RIGHT_STYLE, cellStyle: RIGHT_STYLE },
        { header: 'Trạng thái', key: 'status', cellViewType: CellViewTypes.BADGE, badge: (row: SampleTicketRow) => QA_TICKET_STATUS_BADGE[row.status] },
        { header: 'Thao tác', key: 'actions', cellViewType: CellViewTypes.ACTIONS, actions: this._rowActions, headerContainerStyle: 'width: 100px; text-align: center' },
    ];

    constructor() {
        super();
        effect(() => {
            this.projectId();
            this.documentTypeId();
            this.reloadToken();
            untracked(() => this.load());
        });
    }

    get summaryText() {
        return this.showPassed ? `${formatNumber(this.totalRecords)} phiếu` : `${formatNumber(this.totalRecords)} phiếu chưa xong`;
    }

    toggleShowPassed() {
        this.showPassed = !this.showPassed;
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.load();
    }

    onAction(event: ITableEvent<SampleTicketRow>) {
        const ticket = event.row!;
        if (event.type === TICKET_ACTIONS.SAMPLE) {
            this.confirmSample(ticket);
        } else {
            this.openTicket.emit({ ticketId: ticket.id, isSample: event.type === TICKET_ACTIONS.REVIEW });
        }
    }

    private canWork(ticket: IQaSampleTicket, status: string) {
        const isAssignee = this._isAdmin || ticket.qaUserId === this._sharedService.currentUser?.id;
        return ticket.status === status && this.isProjectDoing() && isAssignee;
    }

    // Số mẫu chỉ có sau khi bốc (phiếu chờ chưa chụp cấu hình)
    private confirmSample(ticket: IQaSampleTicket) {
        const message =
            `Bốc mẫu ngẫu nhiên từ ${formatNumber(ticket.documentCount)} văn bản của phiếu #${ticket.id}? ` +
            'Sau khi bốc, người nhập không sửa được văn bản đã kiểm của phiếu cho tới khi chốt.';
        this.confirmAction({ header: 'Bốc mẫu', message }, () => {
            if (this.sampling) return;
            this.sampling = true;
            this._qaAssignmentService
                .sample(ticket.id)
                .pipe(
                    finalize(() => (this.sampling = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    // Lỗi (361 chưa kiểm xong, 335 phiếu đã đổi…) toast câu BE rồi tải lại khối
                    this.isResponseSucceed(res, true, `Đã bốc mẫu phiếu #${ticket.id}`);
                    this.load();
                });
        });
    }

    private toRow(ticket: IQaSampleTicket): SampleTicketRow {
        return {
            ...ticket,
            ticketLabel: `#${ticket.id}`,
            entryUserLabel: ticket.dataFullName ? `${ticket.dataFullName} (${ticket.dataUserName})` : (ticket.dataUserName ?? '—'),
            documentCountText: formatNumber(ticket.documentCount),
            sampleText: this.sampleText(ticket),
            progressText: this.progressText(ticket),
            roundText: ticket.round ? String(ticket.round) : '—',
        };
    }

    private sampleText(ticket: IQaSampleTicket) {
        if (ticket.failThreshold == null || !ticket.sampleSize) return '—';
        return `${formatNumber(ticket.sampleSize)} · trượt từ ${formatNumber(ticket.failThreshold)}`;
    }

    private progressText(ticket: IQaSampleTicket) {
        if (!ticket.round || !ticket.sampleSize) return '—';
        return `${formatNumber(ticket.reviewedCount)} / ${formatNumber(ticket.sampleSize)} · sai ${formatNumber(ticket.failedCount)}`;
    }

    private load() {
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        const statuses = this.showPassed ? [...QA_TICKET_OPEN_STATUSES, QA_TICKET_STATUS.PASSED] : QA_TICKET_OPEN_STATUSES;
        this._loadSubscription = this._qaAssignmentService
            .findTicketPaging({
                projectId: this.projectId(),
                documentTypeId: this.documentTypeId(),
                mode: QA_TICKET_MODE.SAMPLE,
                statuses,
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.tickets = res.data.items.map((ticket) => this.toRow(ticket));
                this.totalRecords = res.data.totalItems;
            });
    }
}
