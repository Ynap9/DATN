import { Component, DestroyRef, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { BaseComponent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { filter, merge, Subscription, switchMap } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { SharedService } from '@/services/shared.service';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { IArchiveDossierDetail, IArchiveDossierField } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ARCHIVE_DOSSIER_STATUS, ARCHIVE_DOSSIER_STATUSES, ARCHIVE_DOSSIER_URL, ARCHIVE_BOOLEAN_TRUE, ARCHIVE_FIELD_DATA_TYPE, codeWithName, findBadge } from '@/shared/constants/archive.constants';
import { DossierDocumentsComponent } from '../dossier-documents/dossier-documents.component';
import { DossierEditDialogComponent } from '../dossier-edit-dialog/dossier-edit-dialog.component';
import { DossierEditLogComponent } from '../dossier-edit-log/dossier-edit-log.component';
import { DossierEventTabComponent } from '../dossier-event-tab/dossier-event-tab.component';
import { DossierTopicDialogComponent } from '../../topic/dossier-topic-dialog/dossier-topic-dialog.component';
import { DossierMoveGroupDialogComponent, IDossierMoveGroupDialogData } from '../dossier-move-group-dialog/dossier-move-group-dialog.component';

export const DOSSIER_TABS = {
    SPEC: 'spec',
    DOCUMENTS: 'documents',
    EVENTS: 'events',
    EDIT_LOGS: 'edit-logs',
} as const;

// Chi tiết hồ sơ: phần đầu (mã, chế độ, thời hạn, dấu AIP / Xem xét hủy, nút Chuyển nhóm, Cập nhật AIP) + tab Đặc tả (Sửa đặc tả), Tài liệu, Lịch sử xử lý,
// Lịch sử sửa; tab chọn theo query ?tab=
@Component({
    selector: 'app-dossier-detail',
    imports: [SharedImports, PageHeader, StatusBadge, TabsModule, DossierDocumentsComponent, DossierEventTabComponent, DossierEditLogComponent],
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

    // Sửa / khôi phục / chuyển nhóm / cập nhật AIP chỉ khi có quyền và hồ sơ Đang lưu
    get canEdit() {
        return this.canUpdate && this.dossier?.status === ARCHIVE_DOSSIER_STATUS.ACTIVE;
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
        this.confirmAction({ header: 'Cập nhật AIP', message: 'Dựng lại gói AIP từ đặc tả hiện hành? Bản cũ vẫn giữ.' }, () => {
            this._archiveDossierService
                .rebuildAip(this.dossier!.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res, true, 'Đang cập nhật AIP')) return;
                    this.watchAipTask(res.data.backgroundTaskId);
                });
        });
    }

    reload() {
        if (this.dossier) this.load(this.dossier.id);
    }

    // Tác vụ dựng AIP xong (SignalR; mất kết nối thì hỏi lại định kỳ) thì tải lại phần đầu để tag AIP chưa cập nhật mất
    private watchAipTask(taskId: number) {
        this._aipTaskSubscription?.unsubscribe();
        const pushed$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(filter((event) => event.id === taskId));
        const polled$ = pollWhileDisconnected(this._realtimeStatus$).pipe(switchMap(() => this._backgroundTaskService.findById(taskId)));
        this._aipTaskSubscription = merge(pushed$, polled$)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((value) => {
                const task = 'data' in value ? (this.isResponseSucceed(value, false) ? value.data : null) : value;
                if (!task || (task.status !== BACKGROUND_TASK_STATUS.SUCCEEDED && task.status !== BACKGROUND_TASK_STATUS.FAILED)) return;
                this._aipTaskSubscription?.unsubscribe();
                if (task.status === BACKGROUND_TASK_STATUS.FAILED) this.messageError('Cập nhật AIP không thành công, xem chi tiết ở Tiến độ xử lý');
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
                        { label: 'Hồ sơ lưu trữ', routerLink: ARCHIVE_DOSSIER_URL },
                        { label: res.data.fondsCode },
                        { label: res.data.fileCode },
                    ];
                },
                error: () => (this.loading = false),
            });
    }
}
