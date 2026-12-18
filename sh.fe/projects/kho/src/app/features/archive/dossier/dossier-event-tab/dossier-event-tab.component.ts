import { Component, DestroyRef, effect, inject, input, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, SharedImports } from '@app/ui';
import { PaginatorState } from 'primeng/paginator';
import { finalize } from 'rxjs';
import { IPreservationEvent } from '@/models/preservation-event.model';
import { PreservationEventService } from '@/services/preservation-event.service';
import { findBadge, PRESERVATION_EVENT_OUTCOMES, PRESERVATION_EVENT_SCOPE, PRESERVATION_EVENT_SCOPES, PRESERVATION_EVENT_TYPES } from '@/shared/constants/archive.constants';

// Ô sự kiện: nhãn tiếng Việt đậm, mã PREMIS nhỏ mờ bên dưới
@Component({
    selector: 'app-dossier-event-cell',
    template: `
        <span class="block font-semibold">{{ row().label }}</span>
        <span class="block text-xs text-muted-color">{{ row().eventType }}</span>
    `,
})
export class DossierEventCellComponent {
    row = input.required<IPreservationEvent>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}

// Tab Lịch sử xử lý: sự kiện PREMIS của hồ sơ và mọi văn bản của nó, mới → cũ
@Component({
    selector: 'app-dossier-event-tab',
    imports: [SharedImports, DataTable, AppSelectComponent],
    templateUrl: './dossier-event-tab.component.html',
})
export class DossierEventTabComponent extends BaseComponent {
    private readonly _preservationEventService = inject(PreservationEventService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly dossierId = input.required<number>();

    readonly eventTypes = PRESERVATION_EVENT_TYPES;
    readonly scopes = PRESERVATION_EVENT_SCOPES;

    eventType = new FormControl<string | null>(null);
    scope = new FormControl<number>(PRESERVATION_EVENT_SCOPE.ALL, { nonNullable: true });
    events: IPreservationEvent[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    readonly columns: IColumn<IPreservationEvent>[] = [
        { header: 'Thời gian', field: 'eventDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm', cellStyle: 'white-space: nowrap' },
        { header: 'Sự kiện', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DossierEventCellComponent },
        { header: 'Đối tượng', field: 'objectLabel', cellStyle: 'white-space: nowrap' },
        { header: 'Người thực hiện', field: 'agentName' },
        { header: 'Chi tiết', field: 'detail' },
        { header: 'Kết quả', field: 'outcome', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(PRESERVATION_EVENT_OUTCOMES, row.outcome) },
    ];

    constructor() {
        super();
        effect(() => {
            this.dossierId();
            untracked(() => this.search());
        });
    }

    load() {
        this.loading = true;
        this._preservationEventService
            .findByDossier({
                dossierId: this.dossierId(),
                scope: this.scope.value,
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                ...(this.eventType.value ? { eventType: this.eventType.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.events = res.data.items;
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
}
