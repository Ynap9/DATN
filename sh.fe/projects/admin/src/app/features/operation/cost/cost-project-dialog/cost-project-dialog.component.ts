import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { SkeletonModule } from 'primeng/skeleton';
import { catchError, of } from 'rxjs';
import { IGetListCostProjectRow, IViewCostProject } from '@/models/dashboard.model';
import { DashboardService } from '@/services/dashboard.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { WAGE_URL } from '@/shared/constants/wage.constants';
import { IColumn } from '@/shared/models/data-table.models';
import { SharedImports } from '@/shared/import.shared';
import { CostMemberCellComponent, formatCostCell, formatCostMoney } from '../cost-cells';

const RIGHT_STYLE = 'text-align: right';

export interface ICostProjectDialogData {
    projectId: number;
}

const COLUMNS: IColumn<IGetListCostProjectRow>[] = [
    { header: 'Người', key: 'member', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: CostMemberCellComponent },
    { header: 'Vai trò', field: 'role' },
    { header: 'Loại văn bản', field: 'documentTypeName' },
    {
        header: 'Văn bản',
        field: 'documentCount',
        cellViewType: CellViewTypes.NUMBER,
        headerContainerStyle: RIGHT_STYLE,
        cellStyle: RIGHT_STYLE,
    },
    {
        header: 'Ô / lượt chấm',
        field: 'quantity',
        cellViewType: CellViewTypes.NUMBER,
        headerContainerStyle: RIGHT_STYLE,
        cellStyle: RIGHT_STYLE,
    },
    {
        header: 'Thực nhận',
        field: 'actualAmount',
        cellViewType: CellViewTypes.NUMBER,
        headerContainerStyle: RIGHT_STYLE,
        cellStyle: RIGHT_STYLE,
    },
    {
        header: 'Giá công ty',
        field: 'companyAmount',
        cellViewType: CellViewTypes.NUMBER,
        headerContainerStyle: RIGHT_STYLE,
        cellStyle: RIGHT_STYLE,
    },
];

// Chi tiết chi phí một dự án: tiền công theo người × loại văn bản, dòng Không gắn người ở cuối
@Component({
    selector: 'app-cost-project-dialog',
    imports: [SharedImports, DataTable, SkeletonModule],
    templateUrl: './cost-project-dialog.component.html',
})
export class CostProjectDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: ICostProjectDialogData = inject(DynamicDialogConfig).data;
    private readonly _dashboardService = inject(DashboardService);
    private readonly _router = inject(Router);
    private readonly _destroyRef = inject(DestroyRef);

    readonly columns = COLUMNS;
    readonly formatCostMoney = formatCostMoney;

    project: IViewCostProject | null = null;
    footerCells: Record<string, string> | null = null;

    override ngOnInit(): void {
        this.loading = true;
        this._dashboardService
            .findCostProject(this._data.projectId)
            .pipe(
                catchError(() => of(null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.loading = false;
                if (!res || !this.isResponseSucceed(res)) return;
                this.project = res.data;
                this.footerCells = res.data.items.length
                    ? {
                          member: 'Tổng',
                          actualAmount: formatCostCell(res.data.summary.actualAmount),
                          companyAmount: formatCostCell(res.data.summary.companyAmount),
                      }
                    : null;
            });
    }

    openWage() {
        this._ref.close();
        this._router.navigate([WAGE_URL], { queryParams: { projectId: this._data.projectId } });
    }

    close() {
        this._ref.close();
    }
}
