import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableBadge, ITableEvent, SharedImports, StatusBadge, TableEventTypes, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IPublishRequestDetail, IPublishRequestDossier } from '@/models/publish-request.model';
import { PublishRequestService } from '@/services/publish-request.service';
import { ARCHIVE_DOSSIER_URL, findBadge } from '@/shared/constants/archive.constants';
import { PUBLISH_LEVELS, PUBLISH_MAX_LENGTH, PUBLISH_REQUEST_STATUS, PUBLISH_REQUEST_STATUSES } from '@/shared/constants/usage.constants';

export interface IPublishRequestDialogData {
    requestId: number;
    canApprove: boolean;
}

type DossierRow = IPublishRequestDossier & { levelText: string; resultText: string };

const DATE_FORMAT = 'DD/MM/YYYY';

// Một đề xuất công bố: từng hồ sơ mức cũ → mới và khoanh vùng mới; đề xuất Chờ duyệt thì người duyệt Duyệt / Từ chối (từ chối cần ý kiến),
// người đề xuất không tự duyệt. Đóng trả true khi đã xử lý để nơi mở tải lại
@Component({
    selector: 'app-publish-request-dialog',
    imports: [SharedImports, DataTable, StatusBadge, AppInputTextComponent],
    templateUrl: './publish-request-dialog.component.html',
})
export class PublishRequestDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _publishRequestService = inject(PublishRequestService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly data: IPublishRequestDialogData = this._config.data;
    readonly noteMaxLength = PUBLISH_MAX_LENGTH.NOTE;
    readonly note = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(PUBLISH_MAX_LENGTH.NOTE)] });

    request: IPublishRequestDetail | null = null;
    statusBadge: ITableBadge | null = null;
    headerText = '';
    decidedText = '';
    rows: DossierRow[] = [];
    columns: IColumn<DossierRow>[] = [];
    saving = false;

    get canDecide() {
        return this.data.canApprove && this.request?.status === PUBLISH_REQUEST_STATUS.PENDING;
    }

    override ngOnInit(): void {
        this.loading = true;
        this._publishRequestService
            .findById(this.data.requestId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this._ref.close(false);
                    return;
                }
                const request = res.data;
                this.request = request;
                this.statusBadge = findBadge(PUBLISH_REQUEST_STATUSES, request.status);
                this.headerText = [request.proposedByName, Utils.formatDateView(request.proposedDate, DATE_FORMAT), request.reason].filter(Boolean).join(' · ');
                this.decidedText = request.decidedDate
                    ? [request.decidedByName, Utils.formatDateView(request.decidedDate, DATE_FORMAT), request.decisionNote].filter(Boolean).join(' · ')
                    : '';
                const decided = request.status === PUBLISH_REQUEST_STATUS.APPROVED;
                this.rows = request.dossiers.map((dossier) => ({
                    ...dossier,
                    levelText: `${this.shortLevel(dossier.oldLevel)} → ${this.shortLevel(dossier.newLevel)}`,
                    resultText: dossier.applied ? 'Đã áp' : (dossier.skipReason ?? ''),
                }));
                this.columns = [
                    { header: 'Mã hồ sơ', field: 'fileCode', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
                    { header: 'Tiêu đề', field: 'title', cellStyle: 'min-width: 200px' },
                    { header: 'Mức công bố', field: 'levelText', cellStyle: 'white-space: nowrap' },
                    { header: 'Quốc tịch', field: 'newNationalityScopeName', cellStyle: 'white-space: nowrap' },
                    { header: 'Cơ quan', field: 'newOrganizationScopeName', cellStyle: 'white-space: nowrap' },
                    ...(decided ? [{ header: 'Kết quả', field: 'resultText' as const }] : []),
                ];
            });
    }

    close() {
        this._ref.close(false);
    }

    onAction(event: ITableEvent<DossierRow>) {
        if (event.type !== TableEventTypes.CELL_CLICK || !event.row) return;
        this._ref.close(false);
        this.router.navigate([ARCHIVE_DOSSIER_URL, event.row.dossierId]);
    }

    approve() {
        const request = this.request;
        if (!request || this.note.invalid) return;
        this.saving = true;
        this._publishRequestService
            .approve(request.id, this.note.value.trim() || null)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                const skipped = res.data.skippedCount ? `, bỏ qua ${res.data.skippedCount} hồ sơ không còn hợp lệ` : '';
                this.messageSuccess(`Đã duyệt ${request.code}: áp ${res.data.appliedCount} hồ sơ${skipped}`);
                this._ref.close(true);
            });
    }

    reject() {
        const request = this.request;
        const note = this.note.value.trim();
        if (!request || this.note.invalid) return;
        if (!note) {
            this.messageWarning('Nhập ý kiến khi từ chối');
            return;
        }
        this.saving = true;
        this._publishRequestService
            .reject(request.id, note)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, `Đã từ chối ${request.code}`)) this._ref.close(true);
            });
    }

    private shortLevel(level: number) {
        return PUBLISH_LEVELS.find((item) => item.value === level)?.shortLabel ?? String(level);
    }
}
