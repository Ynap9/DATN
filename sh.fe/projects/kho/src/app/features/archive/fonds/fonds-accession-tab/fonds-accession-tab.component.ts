import { Component, DestroyRef, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, SharedImports, Utils } from '@app/ui';
import { finalize } from 'rxjs';
import { IViewFondsAccession } from '@/models/fonds.model';
import { FondsService } from '@/services/fonds.service';
import { ACCESSION_STATUSES } from '@/shared/constants/archive.constants';

type AccessionRow = IViewFondsAccession & { accessionText: string; dateText: string };

const CENTER = 'text-align: center';
const RIGHT = 'text-align: right';

// Các lần nộp vào phông. Số lần nộp đánh theo từng cơ quan (TT05 Đ20.3) nên trong một Sưu tập có thể lặp số giữa các cơ quan
@Component({
    selector: 'app-fonds-accession-tab',
    imports: [SharedImports, DataTable],
    template: `
        @if (!loading && !rows.length) {
            <p class="py-10 text-center text-muted-color">Chưa có lần nộp</p>
        } @else {
            <app-data-table [columns]="columns" [data]="rows" [loading]="loading" [paginator]="false" />
        }
    `,
})
export class FondsAccessionTabComponent extends BaseComponent {
    private readonly _fondsService = inject(FondsService);
    private readonly _destroyRef = inject(DestroyRef);

    fondsId = input.required<number>();

    rows: AccessionRow[] = [];

    readonly columns: IColumn<AccessionRow>[] = [
        { header: 'Lần nộp', field: 'accessionText', headerContainerStyle: 'width: 90px; text-align: center', cellStyle: CENTER },
        { header: 'Ngày', field: 'dateText', cellStyle: 'white-space: nowrap' },
        { header: 'Cơ quan nộp', field: 'agencyName' },
        { header: 'Hồ sơ', field: 'dossierCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Văn bản', field: 'documentCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => ({ label: row.statusName, tone: ACCESSION_STATUSES.find((status) => status.value === row.status)?.tone ?? 'gray' }),
            headerContainerStyle: CENTER,
            cellStyle: CENTER,
        },
        { header: 'Người nạp', field: 'createdByName' },
    ];

    override ngOnInit(): void {
        this.loading = true;
        this._fondsService
            .findAccessions(this.fondsId())
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.map((accession) => ({
                    ...accession,
                    // Lần chưa được cấp số (đang xử lý / lỗi hết) không có số
                    accessionText: accession.accessionNo ? String(accession.accessionNo) : '—',
                    dateText: Utils.formatDateView(accession.createdDate, 'DD/MM/YYYY HH:mm'),
                }));
            });
    }
}
