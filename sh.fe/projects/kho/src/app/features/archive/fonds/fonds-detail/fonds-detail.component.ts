import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, ITableBadge, PageHeader, SharedImports, StatusBadge, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { finalize } from 'rxjs';
import { IViewFondsDetail } from '@/models/fonds.model';
import { FondsService } from '@/services/fonds.service';
import { SharedService } from '@/services/shared.service';
import { FONDS_LANGUAGE_SEPARATOR, FONDS_STATUS, FONDS_STATUSES, FONDS_TYPES, FONDS_URL } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { FondsAccessionTabComponent } from '../fonds-accession-tab/fonds-accession-tab.component';
import { FondsCloseDialogComponent } from '../fonds-close-dialog/fonds-close-dialog.component';
import { FondsEmptyTabComponent } from '../fonds-empty-tab/fonds-empty-tab.component';
import { FondsFormDialogComponent } from '../fonds-form-dialog/fonds-form-dialog.component';
import { FondsGroupTreeComponent } from '../fonds-group-tree/fonds-group-tree.component';

const FONDS_TABS = {
    AGENCY_HISTORY: 'agencyHistory',
    FONDS_HISTORY: 'fondsHistory',
    CLASSIFICATION: 'classification',
    VALUATION_GUIDE: 'valuationGuide',
    ACCESSIONS: 'accessions',
} as const;

// Chi tiết phông: khối đặc tả (số tự tính từ hồ sơ), 5 tab theo thiết kế; 3 tab mô tả do cơ quan nộp gửi kèm lần nộp để trống ở đợt nền.
// Tab đang mở giữ trên URL; mặc định mở Phương án phân loại vì là tab làm việc được ngay
@Component({
    selector: 'app-fonds-detail',
    imports: [SharedImports, PageHeader, StatusBadge, TabsModule, FondsEmptyTabComponent, FondsGroupTreeComponent, FondsAccessionTabComponent],
    templateUrl: './fonds-detail.component.html',
})
export class FondsDetailComponent extends BaseComponent {
    private readonly _fondsService = inject(FondsService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_FONDS_UPDATE);
    readonly fondsId = Number(this._activatedRoute.snapshot.paramMap.get('id'));
    readonly tabs = FONDS_TABS;

    fonds: IViewFondsDetail | null = null;
    breadcrumbs: MenuItem[] = [];
    statusBadge: ITableBadge | null = null;
    groupCount = 0;
    activeTab: string = this.pickTab(this._activatedRoute.snapshot.queryParamMap.get('tab'));

    get isOpen() {
        return this.fonds?.status === FONDS_STATUS.OPEN;
    }

    get typeText() {
        return FONDS_TYPES.find((type) => type.value === this.fonds?.type)?.label ?? '';
    }

    get yearText() {
        if (!this.fonds?.fromYear) return null;
        return this.fonds.fromYear === this.fonds.toYear ? String(this.fonds.fromYear) : `${this.fonds.fromYear} – ${this.fonds.toYear}`;
    }

    // Ghép mã với tên ngôn ngữ ("01 · Tiếng Việt"); BE trả tên theo đúng thứ tự mã
    get languageText() {
        const codes = (this.fonds?.language ?? '').split(FONDS_LANGUAGE_SEPARATOR).map((code) => code.trim()).filter(Boolean);
        return codes.map((code, index) => `${code} · ${this.fonds?.languageNames[index] ?? code}`).join(', ');
    }

    get closedDateText() {
        return Utils.formatDateView(this.fonds?.closedDate);
    }

    override ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading = true;
        this._fondsService
            .findById(this.fondsId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) {
                        this.router.navigate([FONDS_URL]);
                        return;
                    }
                    this.fonds = res.data;
                    this.groupCount = res.data.groupCount;
                    this.breadcrumbs = [{ label: 'Tài liệu lưu trữ' }, { label: 'Phông lưu trữ', routerLink: FONDS_URL }, { label: res.data.code }];
                    const status = FONDS_STATUSES.find((item) => item.value === res.data.status);
                    this.statusBadge = { label: status?.label ?? String(res.data.status), tone: status?.tone ?? 'gray' };
                },
                error: () => this.router.navigate([FONDS_URL]),
            });
    }

    onTabChange(value: string | number | undefined) {
        this.activeTab = String(value);
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { tab: this.activeTab }, replaceUrl: true });
    }

    openEdit() {
        this._dialogService
            .open(FondsFormDialogComponent, { header: 'Sửa phông', width: '44rem', modal: true, closable: true, data: { fondsId: this.fondsId } })
            ?.onClose.subscribe((changed) => changed && this.load());
    }

    openClose() {
        if (!this.fonds) return;
        this._dialogService
            .open(FondsCloseDialogComponent, {
                header: `Đóng phông ${this.fonds.code}`,
                width: '36rem',
                modal: true,
                closable: true,
                data: { fondsId: this.fondsId, fondsCode: this.fonds.code },
            })
            ?.onClose.subscribe((changed) => changed && this.load());
    }

    private pickTab(value: string | null) {
        return value && (Object.values(FONDS_TABS) as string[]).includes(value) ? value : FONDS_TABS.CLASSIFICATION;
    }
}
