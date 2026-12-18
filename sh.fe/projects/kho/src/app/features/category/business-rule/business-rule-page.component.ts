import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { BusinessRuleListComponent } from './business-rule-list/business-rule-list.component';
import { HolidayRuleComponent } from './holiday-rule/holiday-rule.component';
import { HolidayYearComponent } from './holiday-year/holiday-year.component';

const RULE_TABS = {
    LIMIT: 'limit',
    HOLIDAY: 'holiday',
} as const;

const HOLIDAY_TABS = {
    CALENDAR: 'calendar',
    RULE: 'rule',
} as const;

// Khung màn Quy tắc nghiệp vụ: tab Hạn và giới hạn, tab Ngày nghỉ (Lịch nghỉ / Quy tắc ngày lễ). Tab đang mở giữ trên URL để tải lại không mất
@Component({
    selector: 'app-business-rule-page',
    imports: [SharedImports, PageHeader, TabsModule, BusinessRuleListComponent, HolidayYearComponent, HolidayRuleComponent],
    templateUrl: './business-rule-page.component.html',
})
export class BusinessRulePageComponent {
    private readonly _router = inject(Router);
    private readonly _route = inject(ActivatedRoute);

    readonly tabs = RULE_TABS;
    readonly holidayTabs = HOLIDAY_TABS;
    readonly breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Quy tắc nghiệp vụ' }];

    activeTab: string = this.pick(this._route.snapshot.queryParamMap.get('tab'), Object.values(RULE_TABS), RULE_TABS.LIMIT);
    activeHolidayTab: string = this.pick(this._route.snapshot.queryParamMap.get('sub'), Object.values(HOLIDAY_TABS), HOLIDAY_TABS.CALENDAR);

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
        this.syncUrl();
    }

    onHolidayTabChange(value: string | number | undefined) {
        this.activeHolidayTab = String(value);
        this.syncUrl();
    }

    private syncUrl() {
        const sub = this.activeTab === RULE_TABS.HOLIDAY ? this.activeHolidayTab : null;
        this._router.navigate([], { relativeTo: this._route, queryParams: { tab: this.activeTab, sub }, replaceUrl: true });
    }

    private pick(value: string | null, allowed: string[], fallback: string) {
        return value && allowed.includes(value) ? value : fallback;
    }
}
