import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Params } from '@angular/router';
import { ShMultiSelectComponent, ShSelectComponent } from '@sh/ui';
import { MenuItem } from 'primeng/api';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { SkeletonModule } from 'primeng/skeleton';
import { catchError, debounceTime, map, Observable, of, Subject, switchMap } from 'rxjs';
import { IGetListCostProject, IGetListCostUser, IViewCostSummary } from '@/models/dashboard.model';
import { IProjectDropdown } from '@/models/project.model';
import { DashboardService } from '@/services/dashboard.service';
import { ProjectService } from '@/services/project.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import {
    COST_PAGE_SIZE,
    COST_PAGE_SIZE_OPTIONS,
    COST_ROLE_OPTIONS,
    COST_TAB,
    COST_TAB_LABELS,
    CostTab,
} from '@/shared/constants/cost.constants';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { getProjectStatusBadge, PROJECT_STATUSES } from '@/shared/constants/project.constants';
import { IColumn, ITableEvent } from '@/shared/models/data-table.models';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { SharedImports } from '@/shared/import.shared';
import { formatMillions, formatNumber } from '@/shared/utils/number-format';
import {
    COST_OPEN_PROJECT_ACTION,
    COST_OPEN_USER_ACTION,
    CostProjectNameCellComponent,
    CostUserCellComponent,
    formatCostCell,
} from './cost-cells';
import { CostProjectDialogComponent, ICostProjectDialogData } from './cost-project-dialog/cost-project-dialog.component';
import { CostUserDialogComponent, ICostUserDialogData } from './cost-user-dialog/cost-user-dialog.component';

const SEARCH_DEBOUNCE_MS = 400;
const RIGHT_STYLE = 'text-align: right';
// Giữ cột tên đủ rộng ở màn 1366 px, không bị ép xuống nhiều dòng
const NAME_STYLE = 'min-width: 220px';
const DIALOG_WIDTH = '1060px';
// Chỉ cần totalItems để hiện số cạnh tab không đang mở
const COUNT_PAGE_SIZE = 1;
const TOTAL_LABEL = 'Tổng theo bộ lọc';

type CostRow = IGetListCostProject | IGetListCostUser;

interface ICostPage {
    items: CostRow[];
    totalItems: number;
    footer: Record<string, string>;
}

const moneyColumns = (): IColumn<CostRow>[] => [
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
    {
        header: 'Chênh lệch',
        field: 'difference',
        cellViewType: CellViewTypes.NUMBER,
        headerContainerStyle: RIGHT_STYLE,
        cellStyle: RIGHT_STYLE,
    },
];

const countColumn = (header: string, field: string): IColumn<CostRow> => ({
    header,
    field,
    cellViewType: CellViewTypes.NUMBER,
    headerContainerStyle: RIGHT_STYLE,
    cellStyle: RIGHT_STYLE,
});

const PROJECT_COLUMNS: IColumn<CostRow>[] = [
    {
        header: 'Dự án',
        key: 'name',
        cellViewType: CellViewTypes.CUSTOM_COMP,
        customComponent: CostProjectNameCellComponent,
        cellStyle: NAME_STYLE,
    },
    {
        header: 'Giai đoạn',
        key: 'status',
        cellViewType: CellViewTypes.BADGE,
        badge: (row) => getProjectStatusBadge((row as IGetListCostProject).status),
    },
    { header: 'Data · QA', field: 'membersText' },
    countColumn('Văn bản', 'totalDocuments'),
    {
        header: 'Đã kiểm',
        field: 'checkedPercent',
        cellViewType: CellViewTypes.PROGRESS,
        progressTooltip: (row) => {
            const project = row as IGetListCostProject;
            return `${formatNumber(project.checkedDocuments)} / ${formatNumber(project.totalDocuments)} văn bản`;
        },
    },
    countColumn('QA đạt', 'qaPassedDocuments'),
    ...moneyColumns(),
];

const USER_COLUMNS: IColumn<CostRow>[] = [
    {
        header: 'Người',
        key: 'user',
        cellViewType: CellViewTypes.CUSTOM_COMP,
        customComponent: CostUserCellComponent,
        cellStyle: NAME_STYLE,
    },
    { header: 'Vai trò', field: 'role' },
    countColumn('Dự án', 'projectCount'),
    countColumn('Đang giữ', 'heldDocuments'),
    countColumn('Đã kiểm / chấm', 'doneCount'),
    countColumn('Chưa xong', 'notDoneDocuments'),
    ...moneyColumns(),
];

@Component({
    selector: 'app-cost-list',
    imports: [
        SharedImports,
        DataTable,
        PageHeader,
        ShSelectComponent,
        ShMultiSelectComponent,
        IconFieldModule,
        InputIconModule,
        SkeletonModule,
    ],
    templateUrl: './cost-list.component.html',
    styleUrl: './cost-list.component.scss',
})
export class CostListComponent extends BaseComponent {
    private readonly _dashboardService = inject(DashboardService);
    private readonly _projectService = inject(ProjectService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _load$ = new Subject<CostTab>();

    readonly tabs = [COST_TAB.PROJECT, COST_TAB.USER];
    readonly tabLabels = COST_TAB_LABELS;
    readonly costTab = COST_TAB;
    readonly statusOptions = PROJECT_STATUSES;
    readonly roleOptions = COST_ROLE_OPTIONS;
    readonly pageSizeOptions = COST_PAGE_SIZE_OPTIONS;
    readonly breadcrumbs: MenuItem[] = [{ label: 'Vận hành' }, { label: 'Chi phí' }];
    readonly keyword = new FormControl('', { nonNullable: true });
    readonly formatMillions = formatMillions;
    readonly formatNumber = formatNumber;

    summary: IViewCostSummary | null = null;
    summaryLoading = false;
    projectOptions: IProjectDropdown[] = [];
    // Số dòng cạnh tên tab; null = chưa tải
    counts: Record<CostTab, number | null> = { [COST_TAB.PROJECT]: null, [COST_TAB.USER]: null };
    tab: CostTab = COST_TAB.PROJECT;
    statuses: number[] = [];
    role: string | null = null;
    projectId: number | null = null;
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = COST_PAGE_SIZE;
    rows: CostRow[] = [];
    footerCells: Record<string, string> | null = null;
    override totalRecords = 0;

    get columns() {
        return this.tab === COST_TAB.PROJECT ? PROJECT_COLUMNS : USER_COLUMNS;
    }

    get searchKeyword() {
        return this.keyword.value.trim();
    }

    get hasFilter() {
        return !!this.searchKeyword || !!this.statuses.length || !!this.role || !!this.projectId;
    }

    override ngOnInit(): void {
        this._load$
            .pipe(
                switchMap((tab) => {
                    this.loading = true;
                    return this.findPage(tab, this.pageNumber, this.pageSize).pipe(catchError(() => of(null)));
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((page) => {
                this.loading = false;
                if (!page) return;
                this.rows = page.items;
                this.totalRecords = page.totalItems;
                this.counts[this.tab] = page.totalItems;
                this.footerCells = page.items.length ? page.footer : null;
            });
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), takeUntilDestroyed(this._destroyRef))
            .subscribe((keyword) => this.navigate({ keyword: keyword.trim(), pageNumber: null }));
        this._projectService
            .findDropdown()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.projectOptions = [...res.data].sort((a, b) => a.name.localeCompare(b.name, 'vi'));
                }
            });
        this.loadSummary();
        this._activatedRoute.queryParamMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.applyUrl());
    }

    refresh() {
        this.loadSummary();
        this.loadOtherCount();
        this._load$.next(this.tab);
    }

    // Bộ lọc thuộc từng tab nên đổi tab thì bỏ lọc và về trang 1
    selectTab(tab: CostTab) {
        if (tab === this.tab) return;
        this.navigate({
            tab: tab === COST_TAB.PROJECT ? null : tab,
            keyword: null,
            statuses: null,
            role: null,
            projectId: null,
            pageNumber: null,
            pageSize: null,
        });
    }

    // sh-select / sh-multi-select phát lại giá trị lúc khởi tạo nên so với giá trị đang chọn
    onStatusesChange(statuses: number[] | null) {
        const value = [...(statuses ?? [])].sort((a, b) => a - b);
        if (value.join() === this.statuses.join()) return;
        this.navigate({ statuses: value.join() || null, pageNumber: null });
    }

    onRoleChange(role: string | null) {
        if ((role ?? null) === this.role) return;
        this.navigate({ role: role || null, pageNumber: null });
    }

    onProjectChange(projectId: number | null) {
        if ((projectId ?? null) === this.projectId) return;
        this.navigate({ projectId: projectId || null, pageNumber: null });
    }

    onPageChange(event: PaginatorState) {
        const pageSize = event.rows ?? this.pageSize;
        const pageNumber = (event.page ?? 0) + 1;
        this.navigate({
            pageNumber: pageNumber === this.START_PAGE_NUMBER ? null : pageNumber,
            pageSize: pageSize === COST_PAGE_SIZE ? null : pageSize,
        });
    }

    onTableAction(event: ITableEvent<CostRow>) {
        if (event.type === COST_OPEN_PROJECT_ACTION) {
            const project = event.row as IGetListCostProject;
            const data: ICostProjectDialogData = { projectId: project.projectId };
            this._dialogService.open(CostProjectDialogComponent, {
                header: project.name,
                width: DIALOG_WIDTH,
                modal: true,
                closable: true,
                dismissableMask: true,
                data,
            });
        } else if (event.type === COST_OPEN_USER_ACTION) {
            const user = event.row as IGetListCostUser;
            const data: ICostUserDialogData = { userId: user.userId, role: user.role };
            this._dialogService.open(CostUserDialogComponent, {
                header: `${user.fullName || user.userName} · ${user.role}`,
                width: DIALOG_WIDTH,
                modal: true,
                closable: true,
                dismissableMask: true,
                data,
            });
        }
    }

    clearFilters() {
        this.navigate({ keyword: null, statuses: null, role: null, projectId: null, pageNumber: null });
    }

    private loadSummary() {
        this.summaryLoading = true;
        this._dashboardService
            .findCostSummary()
            .pipe(
                catchError(() => of(null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.summaryLoading = false;
                if (res && this.isResponseSucceed(res)) {
                    this.summary = res.data;
                }
            });
    }

    // Tab không mở: số dòng không lọc (bộ lọc bị bỏ khi đổi tab)
    private loadOtherCount() {
        const tab = this.tab === COST_TAB.PROJECT ? COST_TAB.USER : COST_TAB.PROJECT;
        const query = { pageNumber: this.START_PAGE_NUMBER, pageSize: COUNT_PAGE_SIZE };
        const request: Observable<IBaseResponseWithData<{ totalItems: number }>> =
            tab === COST_TAB.PROJECT ? this._dashboardService.findCostProjects(query) : this._dashboardService.findCostUsers(query);
        request
            .pipe(
                catchError(() => of(null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (res && this.isResponseSucceed(res)) {
                    this.counts[tab] = res.data.totalItems;
                }
            });
    }

    // Bộ lọc nằm trên URL (?tab=user&keyword=&statuses=2,3&role=&projectId=&pageNumber=&pageSize=); giá trị lạ bị bỏ qua
    private applyUrl() {
        const params = this._activatedRoute.snapshot.queryParamMap;
        const tab = params.get('tab') === COST_TAB.USER ? COST_TAB.USER : COST_TAB.PROJECT;
        // Mở trang hoặc đổi tab: tải lại số của tab kia (không lọc)
        const isTabChanged = tab !== this.tab || this.counts[tab === COST_TAB.PROJECT ? COST_TAB.USER : COST_TAB.PROJECT] === null;
        this.tab = tab;
        const keyword = params.get('keyword') ?? '';
        if (this.searchKeyword !== keyword) {
            this.keyword.setValue(keyword, { emitEvent: false });
        }
        const statusValues = PROJECT_STATUSES.map((status) => status.value);
        this.statuses =
            tab === COST_TAB.PROJECT
                ? (params.get('statuses') ?? '')
                      .split(',')
                      .map(Number)
                      .filter((value) => statusValues.includes(value))
                      .sort((a, b) => a - b)
                : [];
        const role = params.get('role');
        this.role = tab === COST_TAB.USER && COST_ROLE_OPTIONS.some((option) => option.value === role) ? role : null;
        const projectId = Number(params.get('projectId'));
        this.projectId = tab === COST_TAB.USER && projectId > 0 ? projectId : null;
        const pageSize = Number(params.get('pageSize'));
        this.pageSize = COST_PAGE_SIZE_OPTIONS.includes(pageSize) ? pageSize : COST_PAGE_SIZE;
        this.pageNumber = Math.max(this.START_PAGE_NUMBER, Math.floor(Number(params.get('pageNumber'))) || this.START_PAGE_NUMBER);

        if (isTabChanged) {
            this.rows = [];
            this.footerCells = null;
            this.loadOtherCount();
        }
        this._load$.next(tab);
    }

    private findPage(tab: CostTab, pageNumber: number, pageSize: number): Observable<ICostPage | null> {
        const keyword = this.searchKeyword || undefined;
        if (tab === COST_TAB.PROJECT) {
            return this._dashboardService
                .findCostProjects({ pageNumber, pageSize, keyword, statuses: this.statuses.length ? this.statuses : undefined })
                .pipe(
                    map((res) => {
                        if (!this.isResponseSucceed(res)) return null;
                        const summary = res.data.summary;
                        return {
                            items: res.data.items.map((item) => ({ ...item, membersText: `${item.dataMembers} · ${item.qaMembers}` })),
                            totalItems: res.data.totalItems,
                            footer: {
                                name: TOTAL_LABEL,
                                totalDocuments: formatNumber(summary.totalDocuments),
                                qaPassedDocuments: formatCostCell(summary.qaPassedDocuments),
                                actualAmount: formatNumber(summary.actualAmount),
                                companyAmount: formatCostCell(summary.companyAmount),
                                difference: formatCostCell(summary.difference),
                            },
                        };
                    }),
                );
        }
        return this._dashboardService
            .findCostUsers({ pageNumber, pageSize, keyword, role: this.role ?? undefined, projectId: this.projectId ?? undefined })
            .pipe(
                map((res) => {
                    if (!this.isResponseSucceed(res)) return null;
                    const summary = res.data.summary;
                    return {
                        items: res.data.items,
                        totalItems: res.data.totalItems,
                        footer: {
                            user: TOTAL_LABEL,
                            actualAmount: formatNumber(summary.actualAmount),
                            companyAmount: formatCostCell(summary.companyAmount),
                            difference: formatCostCell(summary.difference),
                        },
                    };
                }),
            );
    }

    private navigate(change: Params) {
        const queryParams = Object.fromEntries(Object.entries(change).map(([key, value]) => [key, value === '' ? null : value]));
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams, queryParamsHandling: 'merge', replaceUrl: true });
    }
}
