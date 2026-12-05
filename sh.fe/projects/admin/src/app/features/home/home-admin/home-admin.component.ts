import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, of, Subject, switchMap } from 'rxjs';
import { IFindDashboard, IViewAdminDashboard } from '@/models/dashboard.model';
import { DashboardService } from '@/services/dashboard.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { ASSIGNMENT_URL } from '@/shared/constants/assignment.constants';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_DEADLINE_URL } from '@/shared/constants/project-deadline.constants';
import { formatDecimal, formatMillions, formatNumber } from '@/shared/utils/number-format';
import {
    buildHomeRange,
    DEFAULT_HOME_RANGE,
    HOME_RANGE,
    HOME_SEVERITY,
    HomeRange,
    IHomeAttentionItem,
    IHomeBarItem,
    IHomeDonutPart,
    parseHomeRange,
} from '../home.constants';
import { HomeAttentionComponent } from '../home-attention/home-attention.component';
import { HomeBarListComponent } from '../home-bar-list/home-bar-list.component';
import { HomeDonutComponent } from '../home-donut/home-donut.component';
import { HomeHeaderComponent } from '../home-header/home-header.component';
import { HomeStatCardComponent } from '../home-stat-card/home-stat-card.component';
import { HomeStateComponent } from '../home-state/home-state.component';
import { HomeAdminFlowComponent } from './home-admin-flow/home-admin-flow.component';

// Đường nhỏ QA đạt lần đầu: khung 96 x 30, mỗi điểm gộp 1 / 3 / 7 ngày theo khoảng 7 / 30 / 90 ngày
const SPARK_WIDTH = 96;
const SPARK_HEIGHT = 30;
const SPARK_GROUP_DAYS: Record<HomeRange, number> = {
    [HOME_RANGE.DAYS_7]: 1,
    [HOME_RANGE.DAYS_30]: 3,
    [HOME_RANGE.DAYS_90]: 7,
};

const DELETED_USER_LABEL = 'Tài khoản đã xoá';

@Component({
    selector: 'app-home-admin',
    imports: [
        HomeHeaderComponent,
        HomeStateComponent,
        HomeStatCardComponent,
        HomeAdminFlowComponent,
        HomeDonutComponent,
        HomeBarListComponent,
        HomeAttentionComponent,
    ],
    templateUrl: './home-admin.component.html',
    styleUrl: './home-admin.component.scss',
})
export class HomeAdminComponent extends BaseComponent {
    private readonly _dashboardService = inject(DashboardService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _filter$ = new Subject<IFindDashboard>();

    readonly canView = this._sharedService.isGranted(PermissionConstants.FUNCTION_DASHBOARD_VIEW);
    readonly formatNumber = formatNumber;
    readonly formatDecimal = formatDecimal;
    readonly formatMillions = formatMillions;

    readonly range = signal<HomeRange>(DEFAULT_HOME_RANGE);
    readonly dashboard = signal<IViewAdminDashboard | null>(null);
    error = false;

    readonly isWeekly = computed(() => this.range() === HOME_RANGE.DAYS_90);

    // Văn bản chưa xong: chưa kiểm, chờ QA, bị trả
    readonly remainingDocuments = computed(() => {
        const documents = this.dashboard()!.documents;
        return documents.total - documents.qaPassed - documents.checkedNoQa;
    });

    // Tỷ lệ QA đạt lần đầu theo từng nhóm ngày, bỏ nhóm không có lượt chấm đầu; dưới 2 điểm thì không vẽ
    readonly firstPassSparkPath = computed(() => {
        const days = this.dashboard()!.days;
        const groupDays = SPARK_GROUP_DAYS[this.range()];
        const rates: number[] = [];
        for (let start = 0; start < days.length; start += groupDays) {
            const group = days.slice(start, start + groupDays);
            const reviews = group.reduce((sum, day) => sum + day.firstReviewCount, 0);
            if (reviews) {
                rates.push(group.reduce((sum, day) => sum + day.firstPassCount, 0) / reviews);
            }
        }
        if (rates.length < 2) {
            return null;
        }
        const min = Math.min(...rates);
        const spread = Math.max(...rates) - min || 1;
        return rates
            .map((rate, index) => {
                const x = 2 + ((SPARK_WIDTH - 4) * index) / (rates.length - 1);
                const y = SPARK_HEIGHT - 3 - ((SPARK_HEIGHT - 6) * (rate - min)) / spread;
                return `${index ? 'L' : 'M'}${x.toFixed(1)} ${y.toFixed(1)}`;
            })
            .join(' ');
    });

    readonly statusParts = computed<IHomeDonutPart[]>(() => {
        const documents = this.dashboard()!.documents;
        return [
            { label: 'QA đạt', value: documents.qaPassed, color: '--app-accent' },
            { label: 'Chờ QA', value: documents.waitingQa, color: '--app-amber' },
            { label: 'Chưa kiểm', value: documents.notChecked, color: '--app-line-strong' },
            { label: 'Bị trả', value: documents.returned, color: '--app-red' },
            ...(documents.checkedNoQa > 0 ? [{ label: 'Đã kiểm (không QA)', value: documents.checkedNoQa, color: '--app-blue' }] : []),
        ];
    });

    // Không còn tên lẫn tên đăng nhập = tài khoản đã bị xoá khỏi hệ thống (xoá mềm vẫn giữ tên)
    readonly entryUsers = computed<IHomeBarItem[]>(() =>
        this.dashboard()!.topEntryUsers.map((user) => ({
            label: user.fullName || user.userName || DELETED_USER_LABEL,
            value: user.documentCount,
        })),
    );

    readonly attentionItems = computed<IHomeAttentionItem[]>(() => {
        const alerts = this.dashboard()!.alerts;
        return [
            {
                count: alerts.overdueProjects.count,
                title: 'Dự án quá hạn',
                severity: HOME_SEVERITY.URGENT,
                note: `trễ ${alerts.overdueProjects.maxOverdueDays} ngày`,
                link: PROJECT_DEADLINE_URL,
            },
            {
                count: alerts.failedTasksToday,
                title: 'Tác vụ nền bị lỗi',
                severity: HOME_SEVERITY.URGENT,
                note: 'trong hôm nay',
                link: BACKGROUND_TASK_URL,
            },
            {
                count: alerts.warningProjects.count,
                title: 'Dự án sắp hết hạn',
                severity: HOME_SEVERITY.ACTION,
                note: `gần nhất còn ${alerts.warningProjects.minDaysLeft} ngày`,
                link: PROJECT_DEADLINE_URL,
            },
            {
                count: alerts.poolDocuments,
                title: 'Văn bản về pool',
                severity: HOME_SEVERITY.ACTION,
                note: 'chờ giao người khác',
                link: ASSIGNMENT_URL,
            },
        ];
    });

    override ngOnInit(): void {
        // Đổi khoảng hoặc Làm mới huỷ request cũ; số cũ giữ nguyên tới khi có số mới
        this._filter$
            .pipe(
                switchMap((query) => this._dashboardService.findAdmin(query).pipe(catchError(() => of(null)))),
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
