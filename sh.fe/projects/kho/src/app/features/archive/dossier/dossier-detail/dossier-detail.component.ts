import { Component, DestroyRef, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { BaseComponent, PageHeader, SharedImports, StatusBadge, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { filter, finalize, merge, Subscription, switchMap } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { SharedService } from '@/services/shared.service';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { readErrorResponse } from '@/shared/utils/file-response';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { IArchiveDossierDetail, IArchiveDossierField } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import {
    ARCHIVE_BOOLEAN_TRUE,
    ARCHIVE_DATA_LABEL,
    ARCHIVE_DOSSIER_STATUS,
    ARCHIVE_DOSSIER_STATUSES,
    ARCHIVE_FIELD_DATA_TYPE,
    codeWithName,
    dossierDocumentUrl,
    findBadge,
    FONDS_URL,
    fondsDossierUrl,
} from '@/shared/constants/archive.constants';
import { DossierEditDialogComponent } from '../dossier-edit-dialog/dossier-edit-dialog.component';
import { DossierEditLogComponent } from '../dossier-edit-log/dossier-edit-log.component';
import { DossierEventTabComponent } from '../dossier-event-tab/dossier-event-tab.component';
import { DossierTopicDialogComponent } from '../../topic/dossier-topic-dialog/dossier-topic-dialog.component';
import { DossierMoveGroupDialogComponent, IDossierMoveGroupDialogData } from '../dossier-move-group-dialog/dossier-move-group-dialog.component';

export const DOSSIER_TABS = {
    SPEC: 'spec',
    EVENTS: 'events',
    EDIT_LOGS: 'edit-logs',
} as const;

// Thông tin hồ sơ: phần đầu (mã, chế độ, thời hạn, dấu AIP / Xem xét hủy, nút Chuyển nhóm, Tải AIP, Cập nhật AIP) + tab Đặc tả (Sửa đặc tả), Lịch sử xử lý,
// Lịch sử sửa; tab chọn theo query ?tab=. Văn bản của hồ sơ là màn riêng (cấp dưới hồ sơ trong Dữ liệu lưu trữ)
const LEGACY_DOCUMENTS_TAB = 'documents';

@Component({
    selector: 'app-dossier-detail',
    imports: [SharedImports, PageHeader, StatusBadge, TabsModule, DossierEventTabComponent, DossierEditLogComponent],
    templateUrl: './dossier-detail.component.html',
})
export class DossierDetailComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _sharedService = inject(SharedService);
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _editLog = viewChild(DossierEditLogComponent);
    private _aipTaskSubscription?: Subscription;

    readonly tabs = DOSSIER_TABS;
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_UPDATE);
    readonly activeStatus = ARCHIVE_DOSSIER_STATUS.ACTIVE;
    readonly canUpdateTopic = this._sharedService.isGranted(PermissionConstants.FUNCTION_TOPIC_UPDATE);

    readonly canViewInternal = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_INTERNAL_VIEW);

    exportingHistory = false;
    downloadingAip = false;
    dossier: IArchiveDossierDetail | null = null;
    breadcrumbs: MenuItem[] = [];
    activeTab: string = DOSSIER_TABS.SPEC;

    override ngOnInit(): void {
        this._activatedRoute.queryParamMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            const tab = params.get('tab');
            // Đường dẫn cũ mở tab Tài liệu (thông báo, dấu trang) chuyển sang màn văn bản của hồ sơ
            if (tab === LEGACY_DOCUMENTS_TAB) {
                this.router.navigateByUrl(dossierDocumentUrl(Number(this._activatedRoute.snapshot.paramMap.get('id'))), { replaceUrl: true });
                return;
            }
            this.activeTab = Object.values(DOSSIER_TABS).some((value) => value === tab) ? tab! : DOSSIER_TABS.SPEC;
        });
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('id'))));
    }

    // Sửa / khôi phục / chuyển nhóm / cập nhật AIP chỉ khi có quyền và hồ sơ Đang lưu
    get canEdit() {
        return this.canUpdate && this.dossier?.status === ARCHIVE_DOSSIER_STATUS.ACTIVE;
    }

    // Gói cũ hơn đặc tả, hoặc máy chủ dấu thời gian lỗi lúc dựng nên gói chưa niêm phong
    get needsAipRebuild() {
        return !!this.dossier && (this.dossier.aipOutdated || !this.dossier.aipSealedDate);
    }

    get canDownloadAip() {
        return this.canViewInternal && (this.dossier?.status === ARCHIVE_DOSSIER_STATUS.ACTIVE || this.isDisposalReview);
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

    // PDF theo thời gian: sự kiện bảo quản, lịch sử sửa đặc tả, nhật ký truy cập của hồ sơ
    exportHistory() {
        this.exportingHistory = true;
        this._archiveDossierService
            .exportHistory(this.dossier!.id)
            .pipe(
                finalize(() => (this.exportingHistory = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) this.isResponseSucceed(error);
                else Utils.makeDownload(response, this._archiveDossierService.api);
            });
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
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: { tab: String(value) }, queryParamsHandling: 'merge', replaceUrl: true });
    }

    openEdit() {
        this._dialogService
            .open(DossierEditDialogComponent, { header: 'Sửa đặc tả hồ sơ', width: '52rem', modal: true, closable: true, data: { dossier: this.dossier } })
            ?.onClose.subscribe((saved) => {
                if (saved) this.reload();
            });
    }

    // Chuyển nhóm riêng hồ sơ này; xong tải lại phần đầu (đường dẫn nhóm, số lần sửa) và tab Lịch sử sửa nếu đang mở
    openMoveGroup() {
        const data: IDossierMoveGroupDialogData = { fondsId: this.dossier!.fondsId, dossiers: [{ id: this.dossier!.id, groupId: this.dossier!.groupId }] };
        this._dialogService
            .open(DossierMoveGroupDialogComponent, { header: 'Chuyển nhóm phân loại', width: '40rem', modal: true, closable: true, data })
            ?.onClose.subscribe((moved) => {
                if (!moved) return;
                this.reload();
                this._editLog()?.load();
            });
    }

    rebuildAip() {
        this.confirmAction({ header: 'Cập nhật AIP', message: 'Dựng lại gói AIP từ đặc tả hiện hành? Kho giữ gói đầu tiên và gói mới nhất.' }, () => this.startAipRebuild(false));
    }

    // Gói đang cũ thì cập nhật trước rồi mới tải; không cập nhật được thì không đưa gói cũ
    downloadAip() {
        if (!this.dossier!.aipOutdated) {
            this.openAip();
            return;
        }
        if (!this.canEdit) {
            this.messageWarning(
                this.isDisposalReview
                    ? 'Gói AIP chưa theo đặc tả hiện hành, hồ sơ đang xem xét hủy nên không cập nhật được'
                    : 'Gói AIP chưa theo đặc tả hiện hành, cần Cập nhật AIP trước khi tải'
            );
            return;
        }
        this.confirmAction({ header: 'Tải AIP', message: 'Gói AIP chưa theo đặc tả hiện hành. Cập nhật gói rồi tải?' }, () => this.startAipRebuild(true));
    }

    reload() {
        if (this.dossier) this.load(this.dossier.id);
    }

    private startAipRebuild(downloadAfter: boolean) {
        this._archiveDossierService
            .rebuildAip(this.dossier!.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đang cập nhật AIP')) return;
                this.downloadingAip = downloadAfter;
                this.watchAipTask(res.data.backgroundTaskId, downloadAfter);
            });
    }

    private openAip() {
        this._archiveDossierService
            .findAipUrl(this.dossier!.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                // Đường dẫn trả tệp đính kèm nên trình duyệt tải về, không rời trang
                if (this.isResponseSucceed(res, false)) window.location.assign(res.data.url);
            });
    }

    // Tác vụ dựng AIP xong (SignalR; mất kết nối thì hỏi lại định kỳ) thì tải lại phần đầu để tag AIP chưa cập nhật mất
    private watchAipTask(taskId: number, downloadAfter: boolean) {
        this._aipTaskSubscription?.unsubscribe();
        const pushed$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(filter((event) => event.id === taskId));
        const polled$ = pollWhileDisconnected(this._realtimeStatus$).pipe(switchMap(() => this._backgroundTaskService.findById(taskId)));
        this._aipTaskSubscription = merge(pushed$, polled$)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((value) => {
                const task = 'data' in value ? (this.isResponseSucceed(value, false) ? value.data : null) : value;
                if (!task || (task.status !== BACKGROUND_TASK_STATUS.SUCCEEDED && task.status !== BACKGROUND_TASK_STATUS.FAILED)) return;
                this._aipTaskSubscription?.unsubscribe();
                this.downloadingAip = false;
                if (task.status === BACKGROUND_TASK_STATUS.FAILED) this.messageError('Cập nhật AIP không thành công, xem chi tiết ở Tiến độ xử lý');
                else if (downloadAfter) this.openAip();
                this.reload();
            });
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
                        { label: ARCHIVE_DATA_LABEL, routerLink: FONDS_URL },
                        { label: res.data.fondsCode, routerLink: fondsDossierUrl(res.data.fondsId) },
                        { label: res.data.fileCode, routerLink: dossierDocumentUrl(res.data.id) },
                        { label: 'Thông tin hồ sơ' },
                    ];
                },
                error: () => (this.loading = false),
            });
    }
}
