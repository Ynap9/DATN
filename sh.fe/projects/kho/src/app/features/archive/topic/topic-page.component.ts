import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { ITopic, ITopicDetail, ITopicDossier } from '@/models/topic.model';
import { SharedService } from '@/services/shared.service';
import { TopicService } from '@/services/topic.service';
import { ARCHIVE_DOSSIER_STATUSES, ARCHIVE_DOSSIER_URL, dossierYearText, findBadge } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { NATIONALITY_SCOPES, ORGANIZATION_SCOPES, publishLevelBadge, scopeLabel } from '@/shared/constants/usage.constants';
import { DossierCodeCellComponent } from '../dossier/dossier-code-cell.component';
import { TopicAddDossierDialogComponent } from './topic-add-dossier-dialog/topic-add-dossier-dialog.component';
import { TopicFormComponent } from './topic-form/topic-form.component';
import { TopicPublicDialogComponent } from './topic-public-dialog/topic-public-dialog.component';

const TOPIC_ACTIONS = {
    REMOVE: 'remove',
} as const;

type TopicDossierRow = ITopicDossier & { yearText: string };

// Chuyên đề: trái danh sách chuyên đề, phải chi tiết và bảng hồ sơ tham chiếu; hồ sơ vẫn ở nguyên phông, bỏ ra chỉ xoá tham chiếu
@Component({
    selector: 'app-topic-page',
    imports: [SharedImports, DataTable, PageHeader],
    templateUrl: './topic-page.component.html',
})
export class TopicPageComponent extends BaseComponent {
    private readonly _topicService = inject(TopicService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_TOPIC_UPDATE);
    // Trưng bày do người duyệt công bố bật (Luật Lưu trữ 2024 Đ43), không cần quyền sửa chuyên đề
    readonly canPublic = this._sharedService.isGranted(PermissionConstants.FUNCTION_PUBLISH_APPROVE);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Chuyên đề' }];
    readonly columns: IColumn<TopicDossierRow>[] = [
        { header: 'Mã hồ sơ', field: 'fileCode', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DossierCodeCellComponent },
        { header: 'Tiêu đề', field: 'title', cellStyle: 'min-width: 280px' },
        { header: 'Phông', field: 'fondsCode', cellStyle: 'white-space: nowrap' },
        { header: 'Thời gian', field: 'yearText', cellStyle: 'white-space: nowrap' },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(ARCHIVE_DOSSIER_STATUSES, row.status) },
        { header: 'Công bố', field: 'publishLevel', cellViewType: CellViewTypes.BADGE, badge: (row) => publishLevelBadge(row.publishLevel) },
        ...(this.canUpdate
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 90px; text-align: center',
                      actions: [{ type: TOPIC_ACTIONS.REMOVE, label: 'Bỏ khỏi chuyên đề', icon: 'pi pi-times' }],
                  },
              ]
            : []),
    ];

    topicsLoading = false;
    topics: ITopic[] = [];
    selectedId: number | null = null;
    topic: ITopicDetail | null = null;

    keyword = new FormControl('', { nonNullable: true });
    dossiers: TopicDossierRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.searchDossiers());
        this.loadTopics();
    }

    // Tải danh sách; giữ chuyên đề đang chọn nếu còn, không thì chọn chuyên đề đầu
    loadTopics(selectId: number | null = this.selectedId) {
        this.topicsLoading = true;
        this._topicService
            .findAll()
            .pipe(
                finalize(() => (this.topicsLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.topics = res.data;
                const id = this.topics.some((topic) => topic.id === selectId) ? selectId : (this.topics[0]?.id ?? null);
                if (id !== this.selectedId || !this.topic) {
                    this.select(id);
                }
            });
    }

    select(id: number | null) {
        this.selectedId = id;
        this.topic = null;
        this.dossiers = [];
        this.totalRecords = 0;
        if (id === null) return;
        this._topicService
            .findById(id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res) && this.selectedId === id) this.topic = res.data;
            });
        this.keyword.setValue('', { emitEvent: false });
        this.searchDossiers();
    }

    loadDossiers() {
        const id = this.selectedId;
        if (id === null) return;
        this.loading = true;
        this._topicService
            .findDossiers(id, { pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res) || this.selectedId !== id) return;
                this.dossiers = res.data.items.map((dossier) => ({ ...dossier, yearText: dossierYearText(dossier.fromYear, dossier.toYear) }));
                this.totalRecords = res.data.totalItems;
            });
    }

    searchDossiers() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.loadDossiers();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.loadDossiers();
    }

    onAction(event: ITableEvent<TopicDossierRow>) {
        const dossier = event.row;
        if (!dossier) return;
        if (event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([ARCHIVE_DOSSIER_URL, dossier.id]);
        } else if (event.type === TOPIC_ACTIONS.REMOVE) {
            this.confirmDelete(
                { header: 'Bỏ khỏi chuyên đề', message: `Bỏ hồ sơ ${dossier.fileCode} khỏi chuyên đề? Hồ sơ vẫn ở nguyên phông và nhóm.`, acceptLabel: 'Bỏ ra' },
                () =>
                    this._topicService
                        .removeDossier(this.selectedId!, dossier.id)
                        .pipe(takeUntilDestroyed(this._destroyRef))
                        .subscribe((res) => this.isResponseSucceed(res, true, 'Đã bỏ hồ sơ khỏi chuyên đề') && this.refresh()),
            );
        }
    }

    openForm(topic?: ITopicDetail) {
        this._dialogService
            .open(TopicFormComponent, { header: topic ? 'Sửa chuyên đề' : 'Thêm chuyên đề', width: '36rem', modal: true, closable: true, data: { topic } })
            ?.onClose.subscribe((id?: number) => {
                if (!id) return;
                this.topic = null;
                this.loadTopics(id);
            });
    }

    openAddDossier() {
        this._dialogService
            .open(TopicAddDossierDialogComponent, { header: `Thêm hồ sơ vào ${this.topic?.name}`, width: '60rem', modal: true, closable: true, data: { topicId: this.selectedId } })
            ?.onClose.subscribe((added) => added && this.refresh());
    }

    confirmDeleteTopic() {
        const topic = this.topic;
        if (!topic) return;
        this.confirmDelete(
            { header: 'Xoá chuyên đề', message: `Xoá chuyên đề ${topic.name}? Chỉ xoá chuyên đề và tham chiếu, ${topic.dossierCount} hồ sơ vẫn ở nguyên phông và nhóm.` },
            () =>
                this._topicService
                    .delete(topic.id)
                    .pipe(takeUntilDestroyed(this._destroyRef))
                    .subscribe((res) => this.isResponseSucceed(res, true, 'Đã xoá chuyên đề') && this.loadTopics(null)),
        );
    }

    // "Trong nước · Cả hai" cho khối trưng bày
    get scopeText() {
        const topic = this.topic;
        return topic ? `Quốc tịch: ${scopeLabel(NATIONALITY_SCOPES, topic.nationalityScope)} · Cơ quan: ${scopeLabel(ORGANIZATION_SCOPES, topic.organizationScope)}` : '';
    }

    openPublic() {
        const topic = this.topic;
        if (!topic) return;
        this._dialogService
            .open(TopicPublicDialogComponent, { header: `Trưng bày ${topic.name}`, width: '36rem', modal: true, closable: true, data: { topic } })
            ?.onClose.subscribe((saved) => saved && this.refresh());
    }

    // Số hồ sơ đổi thì tải lại cả danh sách (số bên trái), chi tiết và bảng
    private refresh() {
        this.topic = null;
        this.loadTopics();
    }
}
