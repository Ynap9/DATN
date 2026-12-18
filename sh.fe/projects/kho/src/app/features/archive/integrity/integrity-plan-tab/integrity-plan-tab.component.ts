import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, SharedImports, TableEventTypes, Utils } from '@app/ui';
import { finalize, forkJoin } from 'rxjs';
import { IFondsCheckStatus, IIntegrityCheckPlanDetail } from '@/models/integrity-check.model';
import { IntegrityCheckService } from '@/services/integrity-check.service';
import { SharedService } from '@/services/shared.service';
import { INTEGRITY_MAX_LENGTH, INTEGRITY_PLAN_YEAR_RANGE } from '@/shared/constants/integrity-check.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';

type FondsRow = IFondsCheckStatus & { id: number; inPlan: boolean; inPlanText: string; lastCheckedText: string };

const RIGHT = 'text-align: right';
const CENTER = 'text-align: center';

// Kế hoạch kiểm tra năm (Đ29.1): một năm một kế hoạch, tick phông kiểm trong năm. Phông chưa kiểm hoặc lần gần nhất cách năm nay
// từ 3 năm tô đỏ (Đ29.2), chỉ để nhắc, không chặn
@Component({
    selector: 'app-integrity-plan-tab',
    imports: [SharedImports, DataTable, AppSelectComponent, AppInputTextComponent],
    templateUrl: './integrity-plan-tab.component.html',
})
export class IntegrityPlanTabComponent extends BaseComponent {
    private readonly _integrityCheckService = inject(IntegrityCheckService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_INTEGRITY_UPDATE);
    readonly maxLength = INTEGRITY_MAX_LENGTH;
    private readonly _currentYear = new Date().getFullYear();
    readonly yearOptions = Array.from({ length: INTEGRITY_PLAN_YEAR_RANGE * 2 + 1 }, (_, index) => {
        const year = this._currentYear + INTEGRITY_PLAN_YEAR_RANGE - index;
        return { value: year, label: `Năm ${year}` };
    });
    readonly columns: IColumn<FondsRow>[] = [
        { header: 'Mã phông', field: 'fondsCode', cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Tên phông', field: 'fondsName' },
        { header: 'Hồ sơ', field: 'dossierCount', cellViewType: CellViewTypes.NUMBER, headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Lần kiểm gần nhất', field: 'lastCheckedText', cellStyle: 'white-space: nowrap' },
        {
            header: 'Hạn 3 năm',
            field: 'isOverdue',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => (row.isOverdue ? { label: 'Quá 3 năm', tone: 'red' } : { label: 'Trong hạn', tone: 'gray' }),
        },
        this.canUpdate
            ? { header: 'Trong kế hoạch', field: 'inPlan', cellViewType: CellViewTypes.CHECKBOX, headerContainerStyle: CENTER, cellStyle: CENTER }
            : { header: 'Trong kế hoạch', field: 'inPlanText', headerContainerStyle: CENTER, cellStyle: CENTER },
    ];

    year = new FormControl<number>(this._currentYear, { nonNullable: true });
    note = new FormControl('', { nonNullable: true });
    plan: IIntegrityCheckPlanDetail | null = null;
    rows: FondsRow[] = [];
    saving = false;

    get planText() {
        if (!this.plan) return `Năm ${this.year.value} chưa có kế hoạch`;
        const createdText = this.plan.createdByName ? ` · lập bởi ${this.plan.createdByName} ${Utils.formatDateView(this.plan.createdDate, 'DD/MM/YYYY')}` : '';
        return `Kế hoạch năm ${this.plan.year} · ${this.plan.fondsIds.length} phông${createdText}`;
    }

    override ngOnInit(): void {
        if (!this.canUpdate) this.note.disable();
        this.year.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.load());
        this.load();
    }

    load() {
        const year = this.year.value;
        this.loading = true;
        forkJoin([this._integrityCheckService.findPlanByYear(year), this._integrityCheckService.findFondsStatus()])
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(([planRes, fondsRes]) => {
                if (!this.isResponseSucceed(planRes) || !this.isResponseSucceed(fondsRes) || year !== this.year.value) return;
                this.plan = planRes.data;
                this.note.setValue(this.plan?.note ?? '');
                const planFondsIds = new Set(this.plan?.fondsIds ?? []);
                this.rows = fondsRes.data.map((fonds) => this.toRow(fonds, planFondsIds.has(fonds.fondsId)));
            });
    }

    onAction(event: ITableEvent<FondsRow>) {
        if (!this.canUpdate) return;
        if (event.type === TableEventTypes.HEADER_CHECKBOX) {
            const inPlan = !this.rows.every((row) => row.inPlan);
            this.rows = this.rows.map((row) => this.toRow(row, inPlan));
        } else if (event.type === TableEventTypes.CELL_CLICK && event.field === 'inPlan' && event.row) {
            const target = event.row;
            this.rows = this.rows.map((row) => (row.fondsId === target.fondsId ? this.toRow(row, !row.inPlan) : row));
        }
    }

    save() {
        const fondsIds = this.rows.filter((row) => row.inPlan).map((row) => row.fondsId);
        if (!fondsIds.length) {
            this.messageWarning('Chọn ít nhất một phông cho kế hoạch');
            return;
        }
        this.saving = true;
        this._integrityCheckService
            .savePlan({ id: this.plan?.id ?? null, year: this.year.value, fondsIds, note: this.note.value.trim() || null })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => this.isResponseSucceed(res, true, `Đã lưu kế hoạch năm ${this.year.value}`) && this.load());
    }

    private toRow(fonds: IFondsCheckStatus, inPlan: boolean): FondsRow {
        return {
            ...fonds,
            id: fonds.fondsId,
            inPlan,
            inPlanText: inPlan ? 'Có' : '',
            lastCheckedText: fonds.lastCheckedDate ? Utils.formatDateView(fonds.lastCheckedDate, 'DD/MM/YYYY') : 'Chưa kiểm',
        };
    }
}
