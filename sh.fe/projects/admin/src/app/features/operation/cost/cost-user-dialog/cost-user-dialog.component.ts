import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { SkeletonModule } from 'primeng/skeleton';
import { catchError, of } from 'rxjs';
import { IGetListCostUserProject, IViewCostUser } from '@/models/dashboard.model';
import { DashboardService } from '@/services/dashboard.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { MEMBER_ROLE } from '@/shared/constants/project-member.constants';
import { getProjectStatusBadge } from '@/shared/constants/project.constants';
import { IColumn } from '@/shared/models/data-table.models';
import { SharedImports } from '@/shared/import.shared';
import { formatNumber } from '@/shared/utils/number-format';
import { formatCostCell, formatCostMoney } from '../cost-cells';

const RIGHT_STYLE = 'text-align: right';

export interface ICostUserDialogData {
    userId: string;
    role: string;
}

const countColumn = (header: string, field: string): IColumn<IGetListCostUserProject> => ({
    header,
    field,
    cellViewType: CellViewTypes.NUMBER,
    headerContainerStyle: RIGHT_STYLE,
    cellStyle: RIGHT_STYLE,
});

// Chi tiết chi phí một người ở một vai: mỗi dự án × loại văn bản một dòng; QA đếm văn bản đã chấm và lượt chấm
@Component({
    selector: 'app-cost-user-dialog',
    imports: [SharedImports, DataTable, SkeletonModule],
    templateUrl: './cost-user-dialog.component.html',
})
export class CostUserDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: ICostUserDialogData = inject(DynamicDialogConfig).data;
    private readonly _dashboardService = inject(DashboardService);
    private readonly _destroyRef = inject(DestroyRef);

    private readonly _isQa = this._data.role === MEMBER_ROLE.QA;

    readonly columns: IColumn<IGetListCostUserProject>[] = [
        { header: 'Dự án', field: 'projectName', cellClass: 'font-semibold' },
        { header: 'Giai đoạn', key: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => getProjectStatusBadge(row.status) },
        { header: 'Loại văn bản', field: 'documentTypeName' },
        countColumn('Đang giữ', 'heldDocuments'),
        countColumn(this._isQa ? 'Đã chấm' : 'Đã kiểm', 'doneCount'),
        countColumn(this._isQa ? 'Lượt chấm' : 'Ô có dữ liệu', 'quantity'),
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
    readonly formatCostMoney = formatCostMoney;

    user: IViewCostUser | null = null;
    footerCells: Record<string, string> | null = null;

    override ngOnInit(): void {
        this.loading = true;
        this._dashboardService
            .findCostUser(this._data.userId, this._data.role)
            .pipe(
                catchError(() => of(null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.loading = false;
                if (!res || !this.isResponseSucceed(res)) return;
                this.user = res.data;
                const summary = res.data.summary;
                this.footerCells = res.data.items.length
                    ? {
                          projectName: 'Tổng',
                          heldDocuments: formatNumber(summary.heldDocuments),
                          doneCount: formatNumber(summary.doneCount),
                          quantity: formatNumber(summary.quantity),
                          actualAmount: formatNumber(summary.actualAmount),
                          companyAmount: formatCostCell(summary.companyAmount),
                      }
                    : null;
            });
    }

    close() {
        this._ref.close();
    }
}
