import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaseComponent, DataTable, IColumn, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IArchiveDossier } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { TopicService } from '@/services/topic.service';
import { ARCHIVE_DOSSIER_STATUS, dossierYearText } from '@/shared/constants/archive.constants';

type DossierRow = IArchiveDossier & { yearText: string };

// Tìm hồ sơ Đang lưu trên toàn kho (không lọc phông) rồi gắn vào chuyên đề; chọn giữ qua các trang, đóng hộp trả true khi đã thêm
@Component({
    selector: 'app-topic-add-dossier-dialog',
    imports: [SharedImports, DataTable],
    templateUrl: './topic-add-dossier-dialog.component.html',
})
export class TopicAddDossierDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _topicService = inject(TopicService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly topicId: number = this._config.data.topicId;
    readonly columns: IColumn<DossierRow>[] = [
        { header: 'Mã hồ sơ', field: 'fileCode', cellStyle: 'white-space: nowrap' },
        { header: 'Tiêu đề', field: 'title', cellStyle: 'min-width: 260px' },
        { header: 'Phông', field: 'fondsCode', cellStyle: 'white-space: nowrap' },
        { header: 'Thời gian', field: 'yearText', cellStyle: 'white-space: nowrap' },
    ];

    keyword = new FormControl('', { nonNullable: true });
    dossiers: DossierRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 10;
    override totalRecords = 0;
    submitting = false;
    // Hồ sơ đã chọn ở mọi trang; ô chọn tất cả của bảng chỉ biết trang đang xem
    selected = new Map<number, DossierRow>();
    pageSelection: DossierRow[] = [];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => {
                this.pageNumber = this.START_PAGE_NUMBER;
                this.load();
            });
        this.load();
    }

    load() {
        this.loading = true;
        this._archiveDossierService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value, status: ARCHIVE_DOSSIER_STATUS.ACTIVE })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.dossiers = res.data.items.map((dossier) => ({ ...dossier, yearText: dossierYearText(dossier.fromYear, dossier.toYear) }));
                this.totalRecords = res.data.totalItems;
                this.pageSelection = this.dossiers.filter((dossier) => this.selected.has(dossier.id));
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onSelectionChange(rows: DossierRow[]) {
        for (const dossier of this.dossiers) {
            if (rows.some((row) => row.id === dossier.id)) {
                this.selected.set(dossier.id, dossier);
            } else {
                this.selected.delete(dossier.id);
            }
        }
        this.pageSelection = rows;
    }

    close() {
        this._ref.close(false);
    }

    submit() {
        this.submitting = true;
        this._topicService
            .addDossiers(this.topicId, [...this.selected.keys()])
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => this.isResponseSucceed(res, true, `Đã thêm ${this.selected.size} hồ sơ vào chuyên đề`) && this._ref.close(true));
    }
}
