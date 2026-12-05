import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { catchError, of, Subject, switchMap } from 'rxjs';
import { ShSelectComponent } from '@sh/ui';
import { IFindLeaderDashboard, IViewLeaderDashboard } from '@/models/dashboard.model';
import { DashboardService } from '@/services/dashboard.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { ASSIGNMENT_URL } from '@/shared/constants/assignment.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_URL } from '@/shared/constants/project.constants';
import { formatDecimal, formatMillions, formatNumber } from '@/shared/utils/number-format';
import {
    buildHomeRange,
    buildStatusParts,
    DEFAULT_HOME_RANGE,
    DELETED_USER_LABEL,
    HOME_NO_PERMISSION_TEXT,
    HOME_RANGE,
    HOME_SEVERITY,
    HomeRange,
    IHomeAttentionItem,
    IHomeBarItem,
    IHomeChartSeries,
    IHomeDonutPart,
    parseHomeRange,
} from '../home.constants';
import { HomeAttentionComponent } from '../home-attention/home-attention.component';
import { HomeBarListComponent } from '../home-bar-list/home-bar-list.component';
import { HomeDailyChartComponent } from '../home-daily-chart/home-daily-chart.component';
import { HomeDonutComponent } from '../home-donut/home-donut.component';
import { HomeHeaderComponent } from '../home-header/home-header.component';
import { HomeStatCardComponent } from '../home-stat-card/home-stat-card.component';
import { HomeStateComponent } from '../home-state/home-state.component';

@Component({
    selector: 'app-home-leader',
    imports: [
        FormsModule,
        ShSelectComponent,
        HomeHeaderComponent,
        HomeStateComponent,
        HomeStatCardComponent,
        HomeDailyChartComponent,
        HomeDonutComponent,
        HomeBarListComponent,
        HomeAttentionComponent,
    ],
    templateUrl: './home-leader.component.html',
    styleUrl: './home-leader.component.scss',
})
export class HomeLeaderComponent extends BaseComponent {
    private readonly _dashboardService = inject(DashboardService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _filter$ = new Subject<IFindLeaderDashboard>();

    readonly canView = this._sharedService.isGranted(PermissionConstants.FUNCTION_ASSIGNMENT_MANAGE);
    readonly canViewQaStats = this._sharedService.isGranted(PermissionConstants.FUNCTION_SUBMISSION_QA_STATS);
    readonly canViewWage = this._sharedService.isGranted(PermissionConstants.FUNCTION_WAGE_VIEW);
    readonly noPermissionText = HOME_NO_PERMISSION_TEXT;
    readonly formatNumber = formatNumber;
    readonly formatDecimal = formatDecimal;
    readonly formatMillions = formatMillions;

    readonly range = signal<HomeRange>(DEFAULT_HOME_RANGE);
    readonly projectId = signal<number | null>(null);
    readonly dashboard = signal<IViewLeaderDashboard | null>(null);
    error = false;

    readonly isWeekly = computed(() => this.range() === HOME_RANGE.DAYS_90);

    // Chọn một dự án thì xét cờ QA của dự án đó; Tất cả dự án thì chỉ ẩn khi mọi dự án đều tắt QA
    readonly hasQa = computed(() => {
        const projects = this.dashboard()!.projects;
        const projectId = this.projectId();
        return projectId === null
            ? projects.some((project) => project.isQaEnabled)
            : !!projects.find((project) => project.id === projectId)?.isQaEnabled;
    });

    // Văn bản còn phải làm: chưa kiểm và bị trả
    readonly remainingDocuments = computed(() => {
        const documents = this.dashboard()!.documents;
        return documents.notChecked + documents.returned;
    });

    readonly dates = computed(() => this.dashboard()!.days.map((day) => day.date));

    readonly outputSeries = computed<IHomeChartSeries[]>(() => {
        const days = this.dashboard()!.days;
        const checked: IHomeChartSeries = { label: 'Đã kiểm', data: days.map((day) => day.checkedCount), color: '--app-accent', type: 'bar' };
        const qaPassed: IHomeChartSeries = { label: 'QA đạt', data: days.map((day) => day.qaPassedCount), color: '--app-blue', type: 'line' };
        return this.hasQa() ? [checked, qaPassed] : [checked];
    });

    readonly statusParts = computed<IHomeDonutPart[]>(() => buildStatusParts(this.dashboard()!.documents));

    // Thanh hai đoạn Đã kiểm / Tồn, cùng thước theo người có tổng lớn nhất
    readonly memberRows = computed(() => {
        const members = this.dashboard()!.members;
        const max = Math.max(0, ...members.map((member) => member.checkedCount + member.holdingNotChecked));
        return members.map((member) => ({
            label: member.fullName || member.userName || DELETED_USER_LABEL,
            checked: member.checkedCount,
            total: member.checkedCount + member.holdingNotChecked,
            checkedWidth: max ? (member.checkedCount / max) * 100 : 0,
            holdingWidth: max ? (member.holdingNotChecked / max) * 100 : 0,
        }));
    });

    readonly wrongFields = computed<IHomeBarItem[]>(() =>
        this.dashboard()!.topWrongFields.map((field) => ({ label: field.name, value: field.wrongCount })),
    );

    readonly attentionItems = computed<IHomeAttentionItem[]>(() => {
        const alerts = this.dashboard()!.alerts;
        return [
            {
                count: alerts.poolDocuments,
                title: 'Văn bản về pool',
                severity: HOME_SEVERITY.URGENT,
                note: 'chưa giao người khác',
                link: ASSIGNMENT_URL,
            },
            {
                count: alerts.unassignedDocuments,
                title: 'Văn bản chưa ai giữ',
                severity: HOME_SEVERITY.ACTION,
                note: 'cần chia phiếu',
                link: ASSIGNMENT_URL,
            },
            {
                count: alerts.warningProjects.count,
                title: 'Dự án sắp hết hạn',
                severity: HOME_SEVERITY.ACTION,
                note: `còn ${alerts.warningProjects.minDaysLeft} ngày`,
                link: PROJECT_URL,
            },
            {
                count: alerts.returnedHeld,
                title: 'Văn bản đang bị trả',
                severity: HOME_SEVERITY.WATCH,
                note: 'người giữ đang sửa',
                link: PROJECT_URL,
            },
        ];
    });

    override ngOnInit(): void {
        // Đổi khoảng / dự án hoặc Làm mới huỷ request cũ; số cũ giữ nguyên tới khi có số mới
        this._filter$
            .pipe(
                switchMap((query) => this._dashboardService.findLeader(query).pipe(catchError(() => of(null)))),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.loading = false;
                this.error = !(res && this.isResponseSucceed(res));
                if (res && !this.error) {
                    this.dashboard.set(res.data);
                }
            });
        this._activatedRoute.queryParamMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            const range = parseHomeRange(params.get('range'));
            // Thiếu / sai ?range= thì ghi mặc định lên URL rồi đợi lượt phát kế tiếp mới tải
            if (params.get('range') !== range) {
                this.changeRange(range);
                return;
            }
            const projectId = Number(params.get('projectId'));
            this.range.set(range);
            this.projectId.set(Number.isInteger(projectId) && projectId > 0 ? projectId : null);
            this.load();
        });
    }

    changeRange(range: HomeRange) {
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { range }, queryParamsHandling: 'merge', replaceUrl: true });
    }

    // null = Tất cả dự án, bỏ ?projectId= khỏi URL
    changeProject(projectId: number | null) {
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { projectId }, queryParamsHandling: 'merge' });
    }

    load() {
        if (!this.canView) {
            return;
        }
        this.loading = true;
        this._filter$.next({ ...buildHomeRange(this.range(), new Date()), projectId: this.projectId() ?? undefined });
    }
}
