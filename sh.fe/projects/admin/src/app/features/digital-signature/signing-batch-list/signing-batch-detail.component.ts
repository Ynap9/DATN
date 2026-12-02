import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DynamicDialogConfig } from 'primeng/dynamicdialog';
import { finalize, timer } from 'rxjs';
import { IViewSigningBatch, IViewSigningBatchFile, IViewSigningBatchZipJob } from '@/models/signing-batch.model';
import { SigningBatchService } from '@/services/signing-batch.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { StatusBadge } from '@/shared/components/status-badge/status-badge.component';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import {
    getSigningBatchStatusBadge,
    getSigningFileStatusBadge,
    SIGNING_FILE_STATUS,
    ZIP_JOB_POLL_INTERVAL_MS,
} from '@/shared/constants/digital-signature.constants';
import { BACKGROUND_JOB_STATUS } from '@/shared/constants/submission.constants';
import { SharedImports } from '@/shared/import.shared';
import { IColumn, ITableEvent } from '@/shared/models/data-table.models';
import { SigningEvidenceComponent } from '../signing-batch/signing-evidence.component';

const CENTER = 'text-align: center';
const FILE_PAGE_SIZE = 20;

const FILE_ACTIONS = {
    EVIDENCE: 'evidence',
    DOWNLOAD: 'download',
} as const;

// Chỉ đọc và tải: xem file trong lô, bằng chứng từng file và tải ZIP các file đã ký
@Component({
    selector: 'app-signing-batch-detail',
    imports: [SharedImports, DataTable, StatusBadge],
    template: `
        @if (batch) {
            <div class="flex flex-col gap-4">
                <div class="flex flex-wrap items-center gap-x-6 gap-y-2 text-sm">
                    <app-status-badge [badge]="batchBadge" />
                    <span>Đã ký <b>{{ batch.signedFiles }}</b> / {{ batch.totalFiles }} file</span>
                    @if (batch.failedFiles) {
                        <span class="text-[var(--app-red)]">Lỗi {{ batch.failedFiles }} file</span>
                    }
                    @if (batch.certificateSubject) {
                        <span class="text-[var(--app-muted)]">Chứng thư: {{ batch.certificateSubject }}</span>
                    }
                </div>
                @if (batch.stopReason) {
                    <p class="m-0 text-[13px] text-[var(--app-amber)]">{{ batch.stopReason }}</p>
                }

                <div class="flex items-center gap-3">
                    <p-button icon="pi pi-download" label="Tải ZIP file đã ký" severity="secondary" [outlined]="true" [loading]="zipping" [disabled]="!batch.signedFiles || zipping" (onClick)="downloadZip()" />
                    @if (zipping) {
                        <span class="text-[13px] text-[var(--app-muted)]">Đang nén, có thể mất vài phút với lô lớn…</span>
                    }
                </div>

                <app-data-table [columns]="columns" [data]="pageRows" [loading]="loading" [pageNumber]="pageNumber" [pageSize]="pageSize"
                    [total]="files.length" [rowsPerPageOptions]="[pageSize]" (pageChange)="onPageChange($event)" (action)="onAction($event)" />
            </div>
        }
    `,
})
export class SigningBatchDetailComponent extends BaseComponent implements OnInit {
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _batchService = inject(SigningBatchService);
    private readonly _destroyRef = inject(DestroyRef);

    batch: IViewSigningBatch | null = null;
    files: IViewSigningBatchFile[] = [];
    pageRows: IViewSigningBatchFile[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    readonly pageSize = FILE_PAGE_SIZE;
    zipping = false;

    readonly columns: IColumn<IViewSigningBatchFile>[] = [
        { header: 'Tên file', field: 'fileName', headerContainerStyle: 'text-align: left', cellStyle: 'text-align: left; word-break: break-all' },
        { header: 'Trạng thái', cellViewType: CellViewTypes.BADGE, badge: (row) => getSigningFileStatusBadge(row.status), headerContainerStyle: CENTER, cellStyle: CENTER },
        { header: 'Mức PAdES', field: 'padesLevel', headerContainerStyle: CENTER, cellStyle: CENTER },
        { header: 'Ký lúc', field: 'signedAt', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm:ss', headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 100px; text-align: center',
            actions: [
                { type: FILE_ACTIONS.EVIDENCE, label: 'Bằng chứng ký số', icon: 'pi pi-shield', visible: (row: IViewSigningBatchFile) => row.status === SIGNING_FILE_STATUS.DONE },
                { type: FILE_ACTIONS.DOWNLOAD, label: 'Tải bản ký', icon: 'pi pi-download', visible: (row: IViewSigningBatchFile) => row.status === SIGNING_FILE_STATUS.DONE },
            ],
        },
    ];

    get batchBadge() {
        return getSigningBatchStatusBadge(this.batch!.status);
    }

    override ngOnInit(): void {
        const batchId: number = this._config.data.batchId;
        this.loading = true;
        this._batchService
            .findById(batchId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.loading = false;
                    return;
                }
                this.batch = res.data;
                this._batchService
                    .getFiles(batchId)
                    .pipe(
                        finalize(() => (this.loading = false)),
                        takeUntilDestroyed(this._destroyRef),
                    )
                    .subscribe((filesRes) => {
                        if (this.isResponseSucceed(filesRes)) {
                            this.files = filesRes.data;
                            this.showPage();
                        }
                    });
            });
    }

    onPageChange(event: { page?: number }) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.showPage();
    }

    onAction(event: ITableEvent<IViewSigningBatchFile>) {
        const file = event.row!;
        if (event.type === FILE_ACTIONS.EVIDENCE) {
            this._dialogService.open(SigningEvidenceComponent, {
                header: 'Bằng chứng ký số',
                width: '30rem',
                position: 'right',
                modal: true,
                closable: true,
                data: { file, batch: this.batch },
            });
        } else if (event.type === FILE_ACTIONS.DOWNLOAD) {
            this._batchService
                .getSignedFileUrl(this.batch!.id, file.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res)) {
                        window.open(res.data, '_blank');
                    }
                });
        }
    }

    downloadZip() {
        this.zipping = true;
        this._batchService
            .createZipJob(this.batch!.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => (this.isResponseSucceed(res) ? this.pollZip(res.data.jobId) : (this.zipping = false)),
                error: () => (this.zipping = false),
            });
    }

    private pollZip(jobId: string) {
        timer(ZIP_JOB_POLL_INTERVAL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() =>
                this._batchService
                    .findZipJob(jobId)
                    .pipe(takeUntilDestroyed(this._destroyRef))
                    .subscribe({
                        next: (res) => (this.isResponseSucceed(res) ? this.onZipJob(res.data) : (this.zipping = false)),
                        error: () => (this.zipping = false),
                    }),
            );
    }

    private onZipJob(job: IViewSigningBatchZipJob) {
        if (job.status === BACKGROUND_JOB_STATUS.DONE && job.downloadUrl) {
            this.zipping = false;
            window.open(job.downloadUrl, '_blank');
        } else if (job.status === BACKGROUND_JOB_STATUS.FAILED) {
            this.zipping = false;
            this.messageError(job.errorMessage ?? '');
        } else {
            this.pollZip(job.jobId);
        }
    }

    private showPage() {
        const start = (this.pageNumber - 1) * this.pageSize;
        this.pageRows = this.files.slice(start, start + this.pageSize);
    }
}
