import { formatDate } from '@angular/common';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, forkJoin, of, Subject, switchMap } from 'rxjs';
import { IGetListMyAssignment } from '@/models/assignment.model';
import { IFindDashboard, IViewQaDashboard } from '@/models/dashboard.model';
import { AssignmentService } from '@/services/assignment.service';
import { DashboardService } from '@/services/dashboard.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { ASSIGNMENT_ROLE } from '@/shared/constants/assignment.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_URL } from '@/shared/constants/project.constants';
import { formatMillions, formatNumber, formatPercent } from '@/shared/utils/number-format';
import {
    buildHomeRange,
    DATE_PARAM_LOCALE,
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
    selector: 'app-home-qa',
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
    templateUrl: './home-qa.component.html',
    styleUrl: './home-qa.component.scss',
})
export class HomeQaComponent extends BaseComponent {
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
    readonly formatPercent = formatPercent;
    readonly formatMillions = formatMillions;
    readonly submissionLink = submissionLink;

    readonly range = signal<HomeRange>(DEFAULT_HOME_RANGE);
    readonly dashboard = signal<IViewQaDashboard | null>(null);
    readonly batches = signal<IGetListMyAssignment[]>([]);
    error = false;

    readonly isWeekly = computed(() => this.range() === HOME_RANGE.DAYS_90);

    readonly latestTime = computed(() => formatWorkedTime(this.dashboard()!.latest?.workedDate ?? null, new Date()));

    readonly dates = computed(() => this.dashboard()!.reviews.days.map((day) => day.date));

    readonly reviewSeries = computed<IHomeChartSeries[]>(() => {
        const days = this.dashboard()!.reviews.days;
        return [
            { label: 'Đạt', data: days.map((day) => day.passedCount), color: '--app-accent', type: 'bar' },
            { label: 'Không đạt', data: days.map((day) => day.failedCount), color: '--app-red', type: 'bar' },
        ];
    });

    readonly resultParts = computed<IHomeDonutPart[]>(() => {
        const reviews = this.dashboard()!.reviews;
        return [
            { label: 'Đạt', value: reviews.passed, color: '--app-accent' },
            { label: 'Không đạt', value: reviews.failed, color: '--app-red' },
        ];
    });

    readonly batchItems = computed<IHomeTicketItem[]>(() =>
        this.batches().map((batch) => ({
            title: `${batch.projectName ?? ''} · ${batch.documentTypeName ?? ''}`,
            done: batch.qaPassed,
            total: batch.total,
            link: pairListLink(batch.projectId, batch.documentTypeId),
        })),
    );

    readonly wrongFields = computed<IHomeBarItem[]>(() =>
        this.dashboard()!.topWrongFields.map((field) => ({ label: field.name, value: field.wrongCount })),
    );

    readonly attentionItems = computed<IHomeAttentionItem[]>(() => {
        const alerts = this.dashboard()!.alerts;
        const waiting = alerts.waiting;
        return [
            // Chỉ báo số: văn bản chấm lại nằm rải nhiều cặp nên không có một danh sách để mở
            {
                count: alerts.rechecked,
                title: 'Đã sửa, chờ chấm lại',
                severity: HOME_SEVERITY.ACTION,
                note: 'ưu tiên chấm trước',
            },
            {
                count: waiting.count,
                title: 'Văn bản chờ chấm',
                severity: HOME_SEVERITY.ACTION,
                note: waiting.oldestBatchDate ? `đợt cũ nhất từ ${formatDate(waiting.oldestBatchDate, 'dd/MM', DATE_PARAM_LOCALE)}` : 'chờ chấm',
                link: waiting.projectId && waiting.documentTypeId ? pairListLink(waiting.projectId, waiting.documentTypeId) : undefined,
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
        // Đợt QA không theo khoảng ngày nhưng tải cùng lượt để Làm mới cập nhật cả hai; lỗi đợt thì coi như không có đợt
        this._filter$
            .pipe(
                switchMap((query) =>
                    forkJoin({
                        dashboard: this._dashboardService.findQa(query).pipe(catchError(() => of(null))),
                        batches: this._assignmentService
                            .findMyAssignments({ kind: ASSIGNMENT_ROLE.QA, pageNumber: 1, pageSize: HOME_TICKET_LIMIT })
                            .pipe(catchError(() => of(null))),
                    }),
                ),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(({ dashboard, batches }) => {
                this.loading = false;
                this.error = !(dashboard && this.isResponseSucceed(dashboard));
                if (dashboard && !this.error) {
                    this.dashboard.set(dashboard.data);
                    this.batches.set(batches && this.isResponseSucceed(batches, false) ? batches.data.items : []);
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
