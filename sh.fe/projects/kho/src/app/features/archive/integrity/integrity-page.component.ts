import { Component } from '@angular/core';
import { BaseComponent, PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { IntegrityPlanTabComponent } from './integrity-plan-tab/integrity-plan-tab.component';
import { IntegrityRunTabComponent } from './integrity-run-tab/integrity-run-tab.component';

const INTEGRITY_TABS = {
    PLAN: 'plan',
    RUNS: 'runs',
} as const;

// Kiểm tra tài liệu lưu trữ số (TT05 Đ29): tab Kế hoạch năm theo phông, tab Đợt kiểm; tab đang mở giữ trên URL
@Component({
    selector: 'app-integrity-page',
    imports: [SharedImports, PageHeader, TabsModule, IntegrityPlanTabComponent, IntegrityRunTabComponent],
    template: `
        <app-page-header title="Kiểm tra tài liệu" [breadcrumbs]="breadcrumbs" />
        <p-tabs [value]="activeTab" (valueChange)="onTabChange($event)">
            <p-tablist>
                <p-tab [value]="tabs.PLAN">Kế hoạch</p-tab>
                <p-tab [value]="tabs.RUNS">Đợt kiểm <span class="ml-1 text-xs text-muted-color">{{ runCount }}</span></p-tab>
            </p-tablist>
            <p-tabpanels>
                <p-tabpanel [value]="tabs.PLAN">
                    @if (activeTab === tabs.PLAN) {
                        <app-integrity-plan-tab />
                    }
                </p-tabpanel>
                <p-tabpanel [value]="tabs.RUNS">
                    <app-integrity-run-tab [active]="activeTab === tabs.RUNS" (totalChange)="runCount = $event" />
                </p-tabpanel>
            </p-tabpanels>
        </p-tabs>
    `,
})
export class IntegrityPageComponent extends BaseComponent {
    readonly tabs = INTEGRITY_TABS;
    readonly breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Kiểm tra tài liệu' }];

    activeTab: string = this._activatedRoute.snapshot.queryParamMap.get('tab') === INTEGRITY_TABS.RUNS ? INTEGRITY_TABS.RUNS : INTEGRITY_TABS.PLAN;
    runCount: number | null = null;

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { tab: this.activeTab }, replaceUrl: true });
    }
}
