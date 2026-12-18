import { Component, DestroyRef, inject, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IBaseResponse, IColumn, ITableEvent, SharedImports } from '@app/ui';
import { finalize, Observable } from 'rxjs';
import { IViewFondsGroup } from '@/models/fonds.model';
import { FondsService } from '@/services/fonds.service';
import { FONDS_CLASSIFICATION_TYPES, FONDS_GROUP_MAX_LEVEL, FONDS_GROUP_MOVE } from '@/shared/constants/archive.constants';
import { FondsGroupFormDialogComponent } from '../fonds-group-form-dialog/fonds-group-form-dialog.component';
import { FondsGroupNameCellComponent } from './fonds-group-name-cell.component';

const GROUP_ACTIONS = {
    ADD_CHILD: 'addChild',
    RENAME: 'rename',
    MOVE_UP: 'moveUp',
    MOVE_DOWN: 'moveDown',
    DELETE: 'delete',
} as const;

const RIGHT = 'text-align: right';

// Tab Phương án phân loại: kiểu phân loại (1 trong 6) và cây nhóm lớn / vừa / nhỏ BE trả sẵn theo thứ tự hiển thị kèm số tự đánh.
// Nhóm Chưa phân loại có sẵn, không đổi tên / xoá / chuyển; tối đa 3 cấp
@Component({
    selector: 'app-fonds-group-tree',
    imports: [SharedImports, DataTable, AppSelectComponent],
    templateUrl: './fonds-group-tree.component.html',
})
export class FondsGroupTreeComponent extends BaseComponent {
    private readonly _fondsService = inject(FondsService);
    private readonly _destroyRef = inject(DestroyRef);

    fondsId = input.required<number>();
    initialClassificationType = input.required<number>();
    canUpdate = input<boolean>(false);
    // Số nhóm đổi (thêm / xoá) thì màn chi tiết cập nhật số trên tab
    groupCountChange = output<number>();

    readonly classificationTypes = FONDS_CLASSIFICATION_TYPES;
    classificationType = new FormControl<number | null>(null);
    groups: IViewFondsGroup[] = [];
    groupCount = 0;
    private _savedClassificationType: number | null = null;
    working = false;

    readonly columns: IColumn<IViewFondsGroup>[] = [
        { header: 'Nhóm', field: 'name', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: FondsGroupNameCellComponent },
        { header: 'Hồ sơ', field: 'dossierCount', headerContainerStyle: 'width: 90px; text-align: right', cellStyle: RIGHT },
    ];

    readonly actionColumn: IColumn<IViewFondsGroup> = {
        header: 'Thao tác',
        cellViewType: CellViewTypes.ACTIONS,
        headerContainerStyle: 'width: 100px; text-align: center',
        actions: [
            {
                type: GROUP_ACTIONS.ADD_CHILD,
                label: 'Thêm nhóm con',
                icon: 'pi pi-plus',
                visible: (row: IViewFondsGroup) => !row.isSystem && row.level < FONDS_GROUP_MAX_LEVEL,
            },
            { type: GROUP_ACTIONS.RENAME, label: 'Sửa tên', icon: 'pi pi-pencil', visible: (row: IViewFondsGroup) => !row.isSystem },
            { type: GROUP_ACTIONS.MOVE_UP, label: 'Lên', icon: 'pi pi-arrow-up', visible: (row: IViewFondsGroup) => !row.isSystem },
            { type: GROUP_ACTIONS.MOVE_DOWN, label: 'Xuống', icon: 'pi pi-arrow-down', visible: (row: IViewFondsGroup) => !row.isSystem },
            {
                type: GROUP_ACTIONS.DELETE,
                label: 'Xoá',
                icon: 'pi pi-trash',
                severity: 'danger' as const,
                visible: (row: IViewFondsGroup) => !row.isSystem,
            },
        ],
    };

    tableColumns: IColumn<IViewFondsGroup>[] = this.columns;

    override ngOnInit(): void {
        if (this.canUpdate()) this.tableColumns = [...this.columns, this.actionColumn];
        this._savedClassificationType = this.initialClassificationType();
        this.classificationType.setValue(this._savedClassificationType, { emitEvent: false });
        if (!this.canUpdate()) this.classificationType.disable({ emitEvent: false });
        this.load();
    }

    load() {
        this.loading = true;
        this._fondsService
            .findGroups(this.fondsId())
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.groups = res.data;
                // Đếm như BE: không tính nhóm hệ thống Chưa phân loại
                this.groupCount = res.data.filter((group) => !group.isSystem).length;
                this.groupCountChange.emit(this.groupCount);
            });
    }

    // Đổi kiểu lưu ngay, cây nhóm giữ nguyên; lưu lỗi thì trả ô về kiểu đang lưu
    onClassificationTypeChange() {
        const value = this.classificationType.value;
        if (!value || value === this._savedClassificationType) return;
        this.working = true;
        this._fondsService
            .updateClassificationType(this.fondsId(), value)
            .pipe(
                finalize(() => (this.working = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã đổi kiểu phân loại')) {
                    this._savedClassificationType = value;
                } else {
                    this.classificationType.setValue(this._savedClassificationType, { emitEvent: false });
                }
            });
    }

    openGroupForm(parent?: IViewFondsGroup) {
        this._dialogService
            .open(FondsGroupFormDialogComponent, {
                header: parent ? 'Thêm nhóm con' : 'Thêm nhóm lớn',
                width: '32rem',
                modal: true,
                closable: true,
                data: { fondsId: this.fondsId(), parentId: parent?.id ?? null, parentLabel: parent ? this.groupLabel(parent) : undefined },
            })
            ?.onClose.subscribe((changed) => changed && this.load());
    }

    onAction(event: ITableEvent<IViewFondsGroup>) {
        const group = event.row;
        if (!group) return;
        switch (event.type) {
            case GROUP_ACTIONS.ADD_CHILD:
                this.openGroupForm(group);
                break;
            case GROUP_ACTIONS.RENAME:
                this._dialogService
                    .open(FondsGroupFormDialogComponent, {
                        header: 'Sửa tên nhóm',
                        width: '32rem',
                        modal: true,
                        closable: true,
                        data: { fondsId: this.fondsId(), groupId: group.id, name: group.name },
                    })
                    ?.onClose.subscribe((changed) => changed && this.load());
                break;
            case GROUP_ACTIONS.MOVE_UP:
                this.run(this._fondsService.moveGroup(group.id, FONDS_GROUP_MOVE.UP));
                break;
            case GROUP_ACTIONS.MOVE_DOWN:
                this.run(this._fondsService.moveGroup(group.id, FONDS_GROUP_MOVE.DOWN));
                break;
            case GROUP_ACTIONS.DELETE:
                this.confirmDelete(
                    { header: 'Xoá nhóm', message: `Xoá nhóm ${this.groupLabel(group)}? Chỉ xoá được nhóm không còn hồ sơ và nhóm con.`, acceptLabel: 'Xoá' },
                    () => this.run(this._fondsService.deleteGroup(group.id), 'Đã xoá nhóm'),
                );
                break;
        }
    }

    private run(request: Observable<IBaseResponse>, successMessage = '') {
        this.working = true;
        request
            .pipe(
                finalize(() => (this.working = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, successMessage)) this.load();
            });
    }

    private groupLabel(group: IViewFondsGroup) {
        return group.number ? `${group.number} ${group.name}` : group.name;
    }
}
