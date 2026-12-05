import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, forkJoin, of, Subject, switchMap } from 'rxjs';
import { IGetListMyAssignment } from '@/models/assignment.model';
import { IFindDashboard, IViewDataDashboard } from '@/models/dashboard.model';
import { AssignmentService } from '@/services/assignment.service';
import { DashboardService } from '@/services/dashboard.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { ASSIGNMENT_ROLE } from '@/shared/constants/assignment.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_URL } from '@/shared/constants/project.constants';
import { formatDecimal, formatMillions, formatNumber } from '@/shared/utils/number-format';
import {
    buildHomeRange,
    buildSparkPath,
    buildStatusParts,
    DEFAULT_HOME_RANGE,
    formatWorkedTime,
    HOME_NO_PERMISSION_TEXT,
    HOME_RANGE,
    HOME_SEVERITY,
    HOME_TICKET_LIMIT,
    HomeRange,
    IHomeAttentionItem,
    IHomeBarItem,
    IHomeChartSeries,
    IHomeDonutPart,
    IHomeTicketItem,
    pairListLink,
    parseHomeRange,
    SPARK_GROUP_DAYS,
    submissionLink,
} from '../home.constants';
import { HomeAttentionComponent } from '../home-attention/home-attention.component';
import { HomeBarListComponent } from '../home-bar-list/home-bar-list.component';
import { HomeDailyChartComponent } from '../home-daily-chart/home-daily-chart.component';
import { HomeDonutComponent } from '../home-donut/home-donut.component';
import { HomeHeaderComponent } from '../home-header/home-header.component';
import { HomeLatestComponent } from '../home-latest/home-latest.component';
import { HomeStatCardComponent } from '../home-stat-card/home-stat-card.component';
import { HomeStateComponent } from '../home-state/home-state.component';
import { HomeTicketsComponent } from '../home-tickets/home-tickets.component';

@Component({
    selector: 'app-home-data',
    imports: [
        HomeHeaderComponent,
        HomeStateComponent,
        HomeLatestComponent,
        HomeStatCardComponent,
        HomeDailyChartComponent,
        HomeDonutComponent,
        HomeTicketsComponent,
        HomeBarListComponent,
        HomeAttentionComponent,
    ],
    templateUrl: './home-data.component.html',
    styleUrl: './home-data.component.scss',
})
export class HomeDataComponent extends BaseComponent {
    private readonly _dashboardService = inject(DashboardService);
    private readonly _assignmentService = inject(AssignmentService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _filter$ = new Subject<IFindDashboard>();

    readonly canView = this._sharedService.isGranted(PermissionConstants.FUNCTION_ASSIGNMENT_VIEW_OWN);
    readonly canViewQaStats = this._sharedService.isGranted(PermissionConstants.FUNCTION_SUBMISSION_QA_STATS);
    readonly canViewWage = this._sharedService.isGranted(PermissionConstants.FUNCTION_WAGE_VIEW);
    readonly noPermissionText = HOME_NO_PERMISSION_TEXT;
    readonly formatNumber = formatNumber;
    readonly formatDecimal = formatDecimal;
    readonly formatMillions = formatMillions;
    readonly submissionLink = submissionLink;

    readonly range = signal<HomeRange>(DEFAULT_HOME_RANGE);
    readonly dashboard = signal<IViewDataDashboard | null>(null);
    readonly tickets = signal<IGetListMyAssignment[]>([]);
    error = false;

    readonly isWeekly = computed(() => this.range() === HOME_RANGE.DAYS_90);

    readonly latestTime = computed(() => formatWorkedTime(this.dashboard()!.latest?.workedDate ?? null, new Date()));

    // Số văn bản Đã kiểm theo từng nhóm ngày
    readonly checkedSparkPath = computed(() => {
        const days = this.dashboard()!.checked.days;
        const groupDays = SPARK_GROUP_DAYS[this.range()];
        const counts: number[] = [];
        for (let start = 0; start < days.length; start += groupDays) {
            counts.push(days.slice(start, start + groupDays).reduce((sum, day) => sum + day.checkedCount, 0));
        }
        return buildSparkPath(counts);
    });

    readonly dates = computed(() => this.dashboard()!.checked.days.map((day) => day.date));

    readonly outputSeries = computed<IHomeChartSeries[]>(() => [
        { label: 'Đã kiểm', data: this.dashboard()!.checked.days.map((day) => day.checkedCount), color: '--app-accent', type: 'bar' },
    ]);

    readonly statusParts = computed<IHomeDonutPart[]>(() => buildStatusParts(this.dashboard()!.documents));

    readonly ticketItems = computed<IHomeTicketItem[]>(() =>
        this.tickets().map((ticket) => ({
            title: `${ticket.projectName ?? ''} · ${ticket.documentTypeName ?? ''}`,
            done: ticket.checked,
            total: ticket.total,
            link: pairListLink(ticket.projectId, ticket.documentTypeId),
        })),
    );

    readonly wrongFields = computed<IHomeBarItem[]>(() =>
        this.dashboard()!.topWrongFields.map((field) => ({ label: field.name, value: field.wrongCount })),
    );

    readonly attentionItems = computed<IHomeAttentionItem[]>(() => {
        const alerts = this.dashboard()!.alerts;
        const returnedTwice = alerts.returnedTwice.first;
        const returned = alerts.returned;
        return [
            {
                count: alerts.returnedTwice.count,
                title: 'Đã bị trả 2 lần',
                severity: HOME_SEVERITY.URGENT,
                note: 'trả nữa sẽ về pool',
                link: returnedTwice ? submissionLink(returnedTwice, 'check') : undefined,
            },
            {
                count: returned.count,
                title: 'Văn bản QA trả lại',
                severity: HOME_SEVERITY.ACTION,
                note: 'sửa rồi kiểm lại',
                link: returned.projectId && returned.documentTypeId ? pairListLink(returned.projectId, returned.documentTypeId) : undefined,
            },
            {
                count: alerts.warningProjects.count,
                title: 'Dự án sắp hết hạn',
                severity: HOME_SEVERITY.WATCH,
                note: `còn ${alerts.warningProjects.minDaysLeft} ngày`,
                link: PROJECT_URL,
            },
        ];
    });

    override ngOnInit(): void {
        // Phiếu không theo khoảng ngày nhưng tải cùng lượt để Làm mới cập nhật cả hai; lỗi phiếu thì coi như không có phiếu
        this._filter$
            .pipe(
                switchMap((query) =>
                    forkJoin({
                        dashboard: this._dashboardService.findData(query).pipe(catchError(() => of(null))),
                        tickets: this._assignmentService
                            .findMyAssignments({ kind: ASSIGNMENT_ROLE.DATA, pageNumber: 1, pageSize: HOME_TICKET_LIMIT })
                            .pipe(catchError(() => of(null))),
                    }),
                ),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(({ dashboard, tickets }) => {
                this.loading = false;
                this.error = !(dashboard && this.isResponseSucceed(dashboard));
                if (dashboard && !this.error) {
                    this.dashboard.set(dashboard.data);
                    this.tickets.set(tickets && this.isResponseSucceed(tickets, false) ? tickets.data.items : []);
                }
            });
        this._activatedRoute.queryParamMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            const range = parseHomeRange(params.get('range'));
            // Thiếu / sai ?range= thì ghi mặc định lên URL rồi đợi lượt phát kế tiếp mới tải
            if (params.get('range') !== range) {
                this.changeRange(range);
                return;
            }
            this.range.set(range);
            this.load();
        });
    }

    changeRange(range: HomeRange) {
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { range }, replaceUrl: true });
    }

    load() {
        if (!this.canView) {
            return;
        }
        this.loading = true;
        this._filter$.next(buildHomeRange(this.range(), new Date()));
    }
}
