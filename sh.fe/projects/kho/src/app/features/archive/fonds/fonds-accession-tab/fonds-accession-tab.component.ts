import { Component, DestroyRef, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, SharedImports, Utils } from '@app/ui';
import { finalize } from 'rxjs';
import { IViewFondsAccession } from '@/models/fonds.model';
import { FondsService } from '@/services/fonds.service';
import { SharedService } from '@/services/shared.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SIGNING_ACCESSION_ID_PARAM, SIGNING_BATCH_URL, SIGNING_FONDS_ID_PARAM } from '@/shared/constants/digital-signature.constants';
import { ACCESSION_STATUSES } from '@/shared/constants/archive.constants';

type AccessionRow = IViewFondsAccession & { accessionText: string; dateText: string };

const CENTER = 'text-align: center';
const RIGHT = 'text-align: right';
const SIGN_ACTION = 'sign';

// Các lần nộp vào phông. Số lần nộp đánh theo từng cơ quan (TT05 Đ20.3) nên trong một Sưu tập có thể lặp số giữa các cơ quan
@Component({
    selector: 'app-fonds-accession-tab',
    imports: [SharedImports, DataTable],
    template: `
        @if (!loading && !rows.length) {
            <p class="py-10 text-center text-muted-color">Chưa có lần nộp</p>
        } @else {
            <app-data-table [columns]="columns" [data]="rows" [loading]="loading" [paginator]="false" (action)="onAction($event)" />
        }
    `,
})
export class FondsAccessionTabComponent extends BaseComponent {
    private readonly _fondsService = inject(FondsService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _canSign = inject(SharedService).isGranted(PermissionConstants.FUNCTION_SYSTEM_SIGN);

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
        ...(this._canSign
            ? [{ header: 'Thao tác', cellViewType: CellViewTypes.ACTIONS, headerContainerStyle: 'width: 90px; text-align: center', actions: [{ type: SIGN_ACTION, label: 'Ký số văn bản chưa ký', icon: 'pi pi-signature' }] }]
            : []),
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

    // Sang màn Ký số với nguồn kho lưu trữ chọn sẵn phông và lần nạp
    onAction(event: ITableEvent<AccessionRow>) {
        if (event.type !== SIGN_ACTION) return;
        this.router.navigate([SIGNING_BATCH_URL], { queryParams: { [SIGNING_FONDS_ID_PARAM]: this.fondsId(), [SIGNING_ACCESSION_ID_PARAM]: event.row!.id } });
    }
}
