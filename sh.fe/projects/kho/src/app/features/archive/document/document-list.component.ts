import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IArchiveTreeFonds } from '@/models/archive-dossier.model';
import { IArchiveDocumentCondition, IArchiveDocumentType, IArchiveFilterField } from '@/models/archive-document.model';
import { ArchiveDocumentService } from '@/services/archive-document.service';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ARCHIVE_DOSSIER_URL, ARCHIVE_FIELD_DATA_TYPE, ARCHIVE_OPERATOR, ARCHIVE_OPERATOR_LABELS } from '@/shared/constants/archive.constants';
import { DOSSIER_TABS } from '../dossier/dossier-detail/dossier-detail.component';
import { DocumentFilterDialogComponent } from './document-filter-dialog.component';

type DocumentRow = { id: number; dossierId: number } & Record<string, string | number | null>;

// Văn bản lưu trữ: tra văn bản trên cả kho theo phông / nhóm / loại và điều kiện từng trường; cột theo BE trả
@Component({
    selector: 'app-document-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './document-list.component.html',
})
export class DocumentListComponent extends BaseComponent {
    private readonly _archiveDocumentService = inject(ArchiveDocumentService);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Văn bản lưu trữ' }];

    keyword = new FormControl('', { nonNullable: true });
    fonds = new FormControl<number | null>(null);
    group = new FormControl<number | null>(null);
    documentType = new FormControl<number | null>(null);
    fondsList: IArchiveTreeFonds[] = [];
    fondsOptions: { value: number; label: string }[] = [];
    groupOptions: { value: number; label: string }[] = [];
    documentTypeOptions: (IArchiveDocumentType & { label: string })[] = [];
    filterFields: IArchiveFilterField[] = [];
    conditions: IArchiveDocumentCondition[] = [];

    rows: DocumentRow[] = [];
    columns: IColumn<DocumentRow>[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this._archiveDossierService
            .findTree()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.fondsList = res.data.fonds;
                this.fondsOptions = res.data.fonds.map((fonds) => ({ value: fonds.id, label: `${fonds.code} · ${fonds.name}` }));
            });
        this._archiveDocumentService
            .findDocumentTypes()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.documentTypeOptions = res.data.map((type) => ({ ...type, label: `${type.code} · ${type.name}` }));
            });
        this.loadFilterFields(false);
        this.load();
    }

    get hasFilter() {
        return !!(this.keyword.value || this.fonds.value || this.group.value || this.documentType.value || this.conditions.length);
    }

    load() {
        this.loading = true;
        this._archiveDocumentService
            .search({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value,
                fondsId: this.fonds.value,
                groupId: this.group.value,
                documentTypeId: this.documentType.value,
                conditions: this.conditions,
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.columns = res.data.columns.map((column, index) => ({ header: column.label, field: column.code, clickable: index === 0, cellStyle: index === 0 ? 'white-space: nowrap' : '' }));
                this.rows = res.data.rows.map((row) => ({ ...row.values, id: row.id, dossierId: row.dossierId }));
                this.totalRecords = res.data.totalItems;
            });
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    // Nhóm theo phông đã chọn, thụt lề theo cấp
    onFondsChange() {
        const fonds = this.fondsList.find((item) => item.id === this.fonds.value);
        this.group.setValue(null);
        this.groupOptions = (fonds?.groups ?? []).map((group) => ({
            value: group.id,
            label: `${'\u00a0'.repeat((group.level - 1) * 3)}${group.number ? group.number + '. ' : ''}${group.name}`,
        }));
        this.search();
    }

    // Đổi loại văn bản thì bỏ điều kiện của trường không còn lọc được
    onDocumentTypeChange() {
        this.loadFilterFields(true);
    }

    openFilter() {
        this._dialogService
            .open(DocumentFilterDialogComponent, {
                header: 'Lọc theo trường',
                width: '52rem',
                modal: true,
                closable: true,
                data: { fields: this.filterFields, conditions: this.conditions, hasDocumentType: !!this.documentType.value },
            })
            ?.onClose.subscribe((conditions?: IArchiveDocumentCondition[]) => {
                if (!conditions) return;
                this.conditions = conditions;
                this.search();
            });
    }

    removeCondition(index: number) {
        this.conditions = this.conditions.filter((_, i) => i !== index);
        this.search();
    }

    clearFilter() {
        this.keyword.setValue('', { emitEvent: false });
        this.fonds.setValue(null);
        this.group.setValue(null);
        this.groupOptions = [];
        const hadType = !!this.documentType.value;
        this.documentType.setValue(null);
        this.conditions = [];
        if (hadType) this.loadFilterFields(false);
        this.search();
    }

    // Chữ của chip điều kiện: "Ngày: 01/01/2001 – 30/06/2001", "Từ khoá chứa "kết hôn"", "Loại văn bản: 32 · Khác"
    conditionText(condition: IArchiveDocumentCondition) {
        const field = this.filterFields.find((item) => item.code === condition.fieldCode);
        const label = field?.label ?? condition.fieldCode;
        if (condition.operator === ARCHIVE_OPERATOR.BETWEEN) return `${label}: ${condition.from ?? '…'} – ${condition.to ?? '…'}`;
        if (condition.operator === ARCHIVE_OPERATOR.CONTAINS) return `${label} chứa "${condition.value}"`;
        if (field?.codeGroup) {
            const code = field.codes.find((item) => item.code === condition.value);
            return `${label}: ${condition.value}${code ? ' · ' + code.name : ''}`;
        }
        if (field?.dataType === ARCHIVE_FIELD_DATA_TYPE.BOOLEAN) return `${label}: ${condition.value === '1' ? 'Có' : 'Không'}`;
        return `${label} ${ARCHIVE_OPERATOR_LABELS[condition.operator]?.toLowerCase() ?? ''} ${condition.value}`;
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    // Bấm dòng mở chi tiết hồ sơ, tab Tài liệu, chọn sẵn văn bản
    onAction(event: ITableEvent<DocumentRow>) {
        if (event.type !== TableEventTypes.CELL_CLICK || !event.row) return;
        this.router.navigate([ARCHIVE_DOSSIER_URL, event.row.dossierId], { queryParams: { tab: DOSSIER_TABS.DOCUMENTS, documentId: event.row.id } });
    }

    private loadFilterFields(dropMissing: boolean) {
        this._archiveDocumentService
            .findFilterFields(this.documentType.value)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.filterFields = res.data;
                if (!dropMissing) return;
                const codes = new Set(res.data.map((field) => field.code));
                this.conditions = this.conditions.filter((condition) => codes.has(condition.fieldCode));
                this.search();
            });
    }
}
