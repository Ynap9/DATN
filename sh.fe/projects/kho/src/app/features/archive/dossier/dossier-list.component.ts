import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IArchiveDossier, IArchiveTree } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { SharedService } from '@/services/shared.service';
import {
    ARCHIVE_DATA_LABEL,
    ARCHIVE_DOSSIER_STATUS,
    ARCHIVE_DOSSIER_STATUSES,
    ARCHIVE_DOSSIER_URL,
    ARCHIVE_MAINTENANCES,
    ARCHIVE_MODES,
    archiveDuplicateUrl,
    archiveGroupLabel,
    dossierDocumentUrl,
    findBadge,
    FONDS_URL,
} from '@/shared/constants/archive.constants';
import { SIGNING_BATCH_URL, SIGNING_FONDS_ID_PARAM } from '@/shared/constants/digital-signature.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PUBLISH_LEVELS, publishLevelBadge } from '@/shared/constants/usage.constants';
import { IPublishProposeDialogData, PublishProposeDialogComponent } from '../../usage/publish/publish-propose-dialog/publish-propose-dialog.component';
import { DossierCodeCellComponent } from './dossier-code-cell.component';
import { DossierImportDialogComponent } from './dossier-import-dialog/dossier-import-dialog.component';
import { DossierMoveGroupDialogComponent, IDossierMoveGroupDialogData } from './dossier-move-group-dialog/dossier-move-group-dialog.component';

const RIGHT = 'text-align: right';

const DOSSIER_ACTIONS = {
    DOCUMENTS: 'documents',
    VIEW: 'view',
} as const;

type DossierRow = IArchiveDossier & { yearText: string; maintenanceText: string; expiryText: string; modeText: string };

// Một dòng của cây Phông → nhóm đã trải phẳng theo thứ tự hiển thị
interface ITreeNode {
    key: string;
    fondsId: number;
    groupId: number | null;
    label: string;
    count: number;
    depth: number;
    hasChildren: boolean;
    parentKey: string | null;
}

@Component({
    selector: 'app-dossier-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './dossier-list.component.html',
})
export class DossierListComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canImport = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_IMPORT);
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_UPDATE);
    // Không có quyền này thì chỉ xem hồ sơ Đang lưu
    readonly canViewInternal = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_INTERNAL_VIEW);
    readonly canPropose = this._sharedService.isGranted(PermissionConstants.FUNCTION_PUBLISH_PROPOSE);
    // Người duyệt công bố hạ mức (tự duyệt ngay)
    readonly canLower = this._sharedService.isGranted(PermissionConstants.FUNCTION_PUBLISH_APPROVE);
    readonly publishLevels = PUBLISH_LEVELS;
    // Vào từ Dữ liệu lưu trữ (/fonds/:fondsId/dossier): chỉ phông đó, cây chỉ còn nhóm phân loại của phông; không có thì mọi phông
    readonly fondsId = Number(this._activatedRoute.snapshot.paramMap.get('fondsId')) || null;
    readonly canViewFonds = this._sharedService.isGranted(PermissionConstants.MENU_FONDS) || this._sharedService.isGranted(PermissionConstants.FUNCTION_FONDS_VIEW);
    // Màn Ký số chọn phông qua API phông nên cần cả quyền xem phông
    readonly canSignArchive = this._sharedService.isGranted(PermissionConstants.FUNCTION_SYSTEM_SIGN) && this.canViewFonds;
    title = 'Hồ sơ lưu trữ';
    breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Hồ sơ lưu trữ' }];
    readonly modes = ARCHIVE_MODES;
    readonly maintenances = ARCHIVE_MAINTENANCES;
    readonly statuses = ARCHIVE_DOSSIER_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    mode = new FormControl<string | null>(null);
    maintenance = new FormControl<string | null>(null);
    publishLevel = new FormControl<number | null>(null);
    status = new FormControl<number>(ARCHIVE_DOSSIER_STATUS.ACTIVE, { nonNullable: true });

    treeLoading = false;
    pendingDuplicateCount = 0;
    nodes: ITreeNode[] = [];
    expanded = new Set<string>();
    selectedKey: string | null = null;

    dossiers: DossierRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;
    columns: IColumn<DossierRow>[] = this.buildColumns();
    // Hồ sơ chọn để chuyển nhóm / công bố, giữ qua các trang; người có quyền công bố giữ cả khi đổi nút cây để đề xuất nhiều phông
    selectedRows: DossierRow[] = [];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.loadTree(true);
    }

    get visibleNodes() {
        return this.nodes.filter((node) => this.isVisible(node));
    }

    get selectedNode() {
        return this.nodes.find((node) => node.key === this.selectedKey) ?? null;
    }

    // Tải cây; lần đầu chọn phông đầu tiên rồi mới tải bảng
    loadTree(selectFirst = false) {
        this.treeLoading = true;
        this._archiveDossierService
            .findTree()
            .pipe(
                finalize(() => (this.treeLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                const fonds = this.fondsId ? res.data.fonds.filter((item) => item.id === this.fondsId) : res.data.fonds;
                this.nodes = this.flatten({ ...res.data, fonds });
                if (this.fondsId && fonds.length) {
                    this.title = fonds[0].name;
                    this.breadcrumbs = [{ label: 'Tài liệu lưu trữ' }, { label: ARCHIVE_DATA_LABEL, routerLink: FONDS_URL }, { label: fonds[0].code }];
                }
                this.pendingDuplicateCount = res.data.pendingDuplicateCount;
                if (selectFirst && this.nodes.length) {
                    this.selectedKey = this.nodes[0].key;
                    this.expanded.add(this.nodes[0].key);
                }
                if (selectFirst) this.load();
            });
    }

    load() {
        const node = this.selectedNode;
        this.loading = true;
        this._archiveDossierService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value,
                status: this.status.value,
                ...(node ? { fondsId: node.fondsId } : {}),
                ...(node?.groupId ? { groupId: node.groupId } : {}),
                ...(this.mode.value ? { mode: this.mode.value } : {}),
                ...(this.maintenance.value ? { maintenance: this.maintenance.value } : {}),
                ...(this.publishLevel.value ? { publishLevel: this.publishLevel.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.dossiers = res.data.items.map((dossier) => ({
                        ...dossier,
                        yearText: dossier.fromYear && dossier.toYear && dossier.fromYear !== dossier.toYear ? `${dossier.fromYear}–${dossier.toYear}` : String(dossier.fromYear ?? dossier.toYear ?? ''),
                        maintenanceText: dossier.maintenanceName ?? dossier.maintenance,
                        expiryText: dossier.expiryYear ? String(dossier.expiryYear) : 'Không',
                        modeText: dossier.modeName ?? dossier.mode,
                    }));
                    this.totalRecords = res.data.totalItems;
                }
            });
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    onStatusChange() {
        this.columns = this.buildColumns();
        this.search();
    }

    // Chip Chờ xử lý trùng: lọc trạng thái này trên mọi phông (đang ở một phông thì trong phông đó)
    showPendingDuplicates() {
        this.selectedKey = this.fondsId ? (this.nodes[0]?.key ?? null) : null;
        this.selectedRows = [];
        this.status.setValue(ARCHIVE_DOSSIER_STATUS.PENDING_DUPLICATE);
        this.onStatusChange();
    }

    // Chuyển nhóm chỉ khi có quyền sửa, đang đứng ở một phông và mọi hồ sơ chọn thuộc phông đó
    get canMoveGroup() {
        const node = this.selectedNode;
        return this.canUpdate && !!node && this.selectedRows.every((row) => row.fondsId === node.fondsId);
    }

    get canPublish() {
        return this.canPropose || this.canLower;
    }

    // Ô chọn hiện khi chuyển nhóm được (một phông) hoặc có quyền công bố (chọn được nhiều phông)
    get canSelect() {
        return (this.canUpdate && !!this.selectedNode) || this.canPublish;
    }

    // Chuyển nhóm và công bố đều chỉ cho hồ sơ Đang lưu
    readonly moveDisabledReason = (row: DossierRow) => (row.status === ARCHIVE_DOSSIER_STATUS.ACTIVE ? null : 'Chỉ chọn hồ sơ Đang lưu');

    selectNode(node: ITreeNode) {
        if (node.key !== this.selectedKey && !this.canPublish) this.selectedRows = [];
        this.selectedKey = node.key;
        this.search();
    }

    toggle(node: ITreeNode, event: Event) {
        event.stopPropagation();
        if (!this.expanded.delete(node.key)) this.expanded.add(node.key);
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    // Bấm mã hồ sơ xuống văn bản của hồ sơ; hồ sơ chờ xử lý trùng mở màn so trùng
    onAction(event: ITableEvent<DossierRow>) {
        const dossier = event.row;
        if (!dossier) return;
        if (dossier.status === ARCHIVE_DOSSIER_STATUS.PENDING_DUPLICATE && (event.type === TableEventTypes.CELL_CLICK || event.type === DOSSIER_ACTIONS.DOCUMENTS)) {
            this.router.navigateByUrl(archiveDuplicateUrl(dossier.id));
        } else if (event.type === TableEventTypes.CELL_CLICK || event.type === DOSSIER_ACTIONS.DOCUMENTS) {
            this.router.navigateByUrl(dossierDocumentUrl(dossier.id));
        } else if (event.type === DOSSIER_ACTIONS.VIEW) {
            this.router.navigateByUrl(`${ARCHIVE_DOSSIER_URL}/${dossier.id}`);
        }
    }

    openFondsInfo() {
        this.router.navigate([FONDS_URL, this.fondsId]);
    }

    // Sang màn Ký số, nguồn kho lưu trữ chọn sẵn phông này
    openSigning() {
        this.router.navigate([SIGNING_BATCH_URL], { queryParams: { [SIGNING_FONDS_ID_PARAM]: this.fondsId } });
    }

    // Đóng hộp (kể cả giữa chừng) thì tải lại cây và bảng vì hồ sơ có thể đã vào kho
    openImport() {
        const node = this.selectedNode;
        this._dialogService
            .open(DossierImportDialogComponent, { header: 'Nạp gói vào kho', width: '52rem', modal: true, closable: true, data: { fondsId: node?.fondsId ?? null } })
            ?.onClose.subscribe(() => {
                this.loadTree();
                this.load();
            });
    }

    // Xong thì bỏ chọn, tải lại cây (số hồ sơ mỗi nhóm) và bảng từ trang đầu: hồ sơ vừa chuyển có thể rời nhóm đang xem, trang cũ có thể trống
    openMoveGroup() {
        const node = this.selectedNode;
        if (!node || !this.selectedRows.length) return;
        const data: IDossierMoveGroupDialogData = { fondsId: node.fondsId, dossiers: this.selectedRows.map((row) => ({ id: row.id, groupId: row.groupId })) };
        this._dialogService
            .open(DossierMoveGroupDialogComponent, { header: 'Chuyển nhóm phân loại', width: '40rem', modal: true, closable: true, data })
            ?.onClose.subscribe((moved) => {
                if (!moved) return;
                this.selectedRows = [];
                this.loadTree();
                this.search();
            });
    }

    // Đề xuất công bố / hạ mức các hồ sơ đã chọn (có thể nhiều phông); xong thì bỏ chọn và tải lại bảng (cột Công bố đổi khi hạ mức tự duyệt)
    openPublish(lower: boolean) {
        if (!this.selectedRows.length) return;
        const data: IPublishProposeDialogData = {
            lower,
            dossiers: this.selectedRows.map((row) => ({ id: row.id, fileCode: row.fileCode, mode: row.mode, publishLevel: row.publishLevel })),
        };
        this._dialogService
            .open(PublishProposeDialogComponent, { header: lower ? 'Hạ mức công bố' : 'Đề xuất công bố', width: '40rem', modal: true, closable: true, data })
            ?.onClose.subscribe((sent) => {
                if (!sent) return;
                this.selectedRows = [];
                this.load();
            });
    }

    private isVisible(node: ITreeNode): boolean {
        if (!node.parentKey) return true;
        const parent = this.nodes.find((item) => item.key === node.parentKey);
        return !!parent && this.expanded.has(parent.key) && this.isVisible(parent);
    }

    // Trải cây: phông rồi nhóm theo cha, giữ thứ tự BE trả trong cùng cấp
    private flatten(tree: IArchiveTree): ITreeNode[] {
        const result: ITreeNode[] = [];
        for (const fonds of tree.fonds) {
            const fondsKey = `f${fonds.id}`;
            result.push({
                key: fondsKey,
                fondsId: fonds.id,
                groupId: null,
                label: `${fonds.code} · ${fonds.name}`,
                count: fonds.dossierCount,
                depth: 0,
                hasChildren: fonds.groups.length > 0,
                parentKey: null,
            });
            const addChildren = (parentId: number | null, parentKey: string, depth: number) => {
                for (const group of fonds.groups.filter((item) => item.parentId === parentId)) {
                    const key = `g${group.id}`;
                    result.push({
                        key,
                        fondsId: fonds.id,
                        groupId: group.id,
                        label: archiveGroupLabel(group),
                        count: group.dossierCount,
                        depth,
                        hasChildren: group.hasChildren,
                        parentKey,
                    });
                    addChildren(group.id, key, depth + 1);
                }
            };
            addChildren(null, fondsKey, 1);
        }
        return result;
    }

    // Cột Trạng thái chỉ hiện khi lọc khác Đang lưu
    private buildColumns(): IColumn<DossierRow>[] {
        const columns: IColumn<DossierRow>[] = [
            { header: 'Mã hồ sơ', field: 'fileCode', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DossierCodeCellComponent },
            { header: 'Tiêu đề', field: 'title', cellStyle: 'min-width: 280px' },
            { header: 'Thời gian', field: 'yearText', cellStyle: 'white-space: nowrap' },
            { header: 'Văn bản', field: 'documentCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
            { header: 'Trang', field: 'numberOfPage', headerContainerStyle: RIGHT, cellStyle: RIGHT },
            { header: 'Thời hạn', field: 'maintenanceText' },
            { header: 'Hết hạn', field: 'expiryText' },
            { header: 'Chế độ', field: 'modeText' },
            { header: 'Công bố', field: 'publishLevel', cellViewType: CellViewTypes.BADGE, badge: (row) => publishLevelBadge(row.publishLevel) },
        ];
        if (this.status?.value !== ARCHIVE_DOSSIER_STATUS.ACTIVE) {
            columns.push({ header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(ARCHIVE_DOSSIER_STATUSES, row.status) });
        }
        columns.push({
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [
                { type: DOSSIER_ACTIONS.DOCUMENTS, label: 'Xem văn bản', icon: 'pi pi-file' },
                { type: DOSSIER_ACTIONS.VIEW, label: 'Thông tin hồ sơ', icon: 'pi pi-info-circle' },
            ],
        });
        return columns;
    }
}
