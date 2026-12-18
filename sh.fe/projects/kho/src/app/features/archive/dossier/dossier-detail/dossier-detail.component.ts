import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { IArchiveDossierDetail, IArchiveDossierField } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ARCHIVE_DOSSIER_STATUS, ARCHIVE_DOSSIER_STATUSES, ARCHIVE_DOSSIER_URL, ARCHIVE_BOOLEAN_TRUE, ARCHIVE_FIELD_DATA_TYPE, codeWithName, findBadge } from '@/shared/constants/archive.constants';
import { DossierDocumentsComponent } from '../dossier-documents/dossier-documents.component';
import { DossierEventTabComponent } from '../dossier-event-tab/dossier-event-tab.component';
import { SharedService } from '@/services/shared.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { DossierTopicDialogComponent } from '../../topic/dossier-topic-dialog/dossier-topic-dialog.component';

export const DOSSIER_TABS = {
    SPEC: 'spec',
    DOCUMENTS: 'documents',
    EVENTS: 'events',
} as const;

// Chi tiết hồ sơ: phần đầu (mã, chế độ, thời hạn, dấu AIP / Xem xét hủy) + tab Đặc tả, Tài liệu, Lịch sử xử lý; tab chọn theo query ?tab=
@Component({
    selector: 'app-dossier-detail',
    imports: [SharedImports, PageHeader, StatusBadge, TabsModule, DossierDocumentsComponent, DossierEventTabComponent],
    templateUrl: './dossier-detail.component.html',
})
export class DossierDetailComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly tabs = DOSSIER_TABS;
    readonly activeStatus = ARCHIVE_DOSSIER_STATUS.ACTIVE;
    readonly canUpdateTopic = this._sharedService.isGranted(PermissionConstants.FUNCTION_TOPIC_UPDATE);

    dossier: IArchiveDossierDetail | null = null;
    breadcrumbs: MenuItem[] = [];
    activeTab: string = DOSSIER_TABS.SPEC;
    documentId: number | null = null;

    override ngOnInit(): void {
        this._activatedRoute.queryParamMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            const tab = params.get('tab');
            this.activeTab = Object.values(DOSSIER_TABS).some((value) => value === tab) ? tab! : DOSSIER_TABS.SPEC;
            this.documentId = Number(params.get('documentId')) || null;
        });
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('id'))));
    }

    get isDisposalReview() {
        return this.dossier?.status === ARCHIVE_DOSSIER_STATUS.DISPOSAL_REVIEW;
    }

    get statusBadge() {
        return findBadge(ARCHIVE_DOSSIER_STATUSES, this.dossier!.status);
    }

    // Giá trị ô đặc tả: danh mục "mã · tên", có / không theo 1 / 0; rỗng hiện "Trống"
    fieldText(field: IArchiveDossierField) {
        if (!field.value) return null;
        if (field.codeGroup) return codeWithName(field.value, field.valueName);
        if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.BOOLEAN) return field.value === ARCHIVE_BOOLEAN_TRUE ? 'Có' : 'Không';
        return field.value;
    }

    // Hồ sơ không Đang lưu chỉ được bỏ khỏi chuyên đề, không gắn mới
    openTopics() {
        this._dialogService.open(DossierTopicDialogComponent, {
            header: `Chuyên đề của hồ sơ ${this.dossier!.fileCode}`,
            width: '32rem',
            modal: true,
            closable: true,
            data: { dossierId: this.dossier!.id, canAdd: this.dossier!.status === ARCHIVE_DOSSIER_STATUS.ACTIVE },
        });
    }

    onTabChange(value: string | number | undefined) {
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { tab: String(value), documentId: null }, queryParamsHandling: 'merge', replaceUrl: true });
    }

    private load(id: number) {
        this.loading = true;
        this._archiveDossierService
            .findById(id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (!this.isResponseSucceed(res)) return;
                    this.dossier = res.data;
                    this.breadcrumbs = [
                        { label: 'Tài liệu lưu trữ' },
                        { label: 'Hồ sơ lưu trữ', routerLink: ARCHIVE_DOSSIER_URL },
                        { label: res.data.fondsCode },
                        { label: res.data.fileCode },
                    ];
                },
                error: () => (this.loading = false),
            });
    }
}
