import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TextareaModule } from 'primeng/textarea';
import { finalize } from 'rxjs';
import { IArchiveTreeFonds, IArchiveTreeGroup } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ARCHIVE_DECISION_NOTE_MAX_LENGTH, archiveGroupLabel } from '@/shared/constants/archive.constants';

// Hồ sơ đem chuyển: chỉ cần mã và nhóm hiện tại
export interface IDossierMoveGroupItem {
    id: number;
    groupId: number;
}

export interface IDossierMoveGroupDialogData {
    fondsId: number;
    dossiers: IDossierMoveGroupItem[];
}

// Hộp Chuyển nhóm phân loại: cây nhóm của phông (số hồ sơ cạnh mỗi nhóm), chỉ chọn được nhóm nhỏ nhất hoặc Chưa phân loại, lý do bắt buộc.
// Đóng trả true khi đã chuyển để nơi mở tải lại
@Component({
    selector: 'app-dossier-move-group-dialog',
    imports: [SharedImports, TextareaModule],
    templateUrl: './dossier-move-group-dialog.component.html',
})
export class DossierMoveGroupDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly data: IDossierMoveGroupDialogData = this._config.data;
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;
    readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });
    readonly groupLabel = archiveGroupLabel;

    fonds: IArchiveTreeFonds | null = null;
    targetId: number | null = null;
    saving = false;

    override ngOnInit(): void {
        this.loading = true;
        this._archiveDossierService
            .findTree()
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.fonds = res.data.fonds.find((fonds) => fonds.id === this.data.fondsId) ?? null;
            });
    }

    // "đang ở <nhóm>" khi mọi hồ sơ chung một nhóm, khác thì "đang ở nhiều nhóm"
    get currentText() {
        const groupIds = new Set(this.data.dossiers.map((dossier) => dossier.groupId));
        if (groupIds.size !== 1) return 'đang ở nhiều nhóm';
        const group = this.fonds?.groups.find((item) => item.id === [...groupIds][0]);
        return group ? `đang ở ${archiveGroupLabel(group)}` : '';
    }

    // Mọi hồ sơ đã ở nhóm đích thì không có gì để chuyển
    get allInTarget() {
        return this.targetId !== null && this.data.dossiers.every((dossier) => dossier.groupId === this.targetId);
    }

    get canMove() {
        return !this.saving && this.targetId !== null && !this.allInTarget && this.reason.valid && this.reason.value.trim().length > 0;
    }

    // Nhóm còn nhóm con không chọn được: hồ sơ chỉ nằm ở nhóm nhỏ nhất
    select(group: IArchiveTreeGroup) {
        if (group.hasChildren) return;
        this.targetId = group.id;
    }

    cancel() {
        this._ref.close(false);
    }

    move() {
        if (!this.canMove) return;
        this.saving = true;
        this._archiveDossierService
            .moveGroup({ dossierIds: this.data.dossiers.map((dossier) => dossier.id), targetGroupId: this.targetId!, reason: this.reason.value.trim() })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, `Đã chuyển ${res.data} hồ sơ`)) return;
                this._ref.close(true);
            });
    }
}
