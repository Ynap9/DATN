import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, IBaseResponse, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IIntegrityCheckRunDetail } from '@/models/integrity-check.model';
import { IntegrityCheckService } from '@/services/integrity-check.service';
import { INTEGRITY_MAX_LENGTH } from '@/shared/constants/integrity-check.constants';

// Biên bản kiểm tra mẫu 01 PL VII (Đ29.4e): hệ thống tự điền thời gian, thiết bị, nội dung, bảng lỗi, người kiểm; viên chức nhập đề xuất
// khắc phục. Biên bản dựng mỗi lần tải, không lưu tệp
@Component({
    selector: 'app-integrity-report-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <p class="mt-0 mb-4 text-sm text-muted-color">
            Thời gian, thiết bị, nội dung kiểm tra, bảng {{ run.errorCount }} lỗi và người kiểm tra tự điền theo đợt kiểm. Lưu đề xuất trước khi tải để biên bản
            in đề xuất mới.
        </p>
        <app-input-text label="Đề xuất phương án khắc phục" [formControl]="proposal" [textarea]="true" [rows]="5" [maxlength]="'' + maxLength.PROPOSAL" />
        <div class="mt-6 flex justify-end gap-2">
            <p-button label="Đóng" severity="secondary" [outlined]="true" (onClick)="close()" />
            @if (canUpdate) {
                <p-button icon="pi pi-save" label="Lưu đề xuất" [outlined]="true" [loading]="saving" [disabled]="!dirty" (onClick)="save()" />
            }
            <p-button icon="pi pi-download" label="Tải biên bản" [loading]="downloading" [disabled]="dirty" (onClick)="download()" />
        </div>
    `,
})
export class IntegrityReportDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _integrityCheckService = inject(IntegrityCheckService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly run: IIntegrityCheckRunDetail = this._config.data.run;
    readonly canUpdate: boolean = this._config.data.canUpdate;
    readonly maxLength = INTEGRITY_MAX_LENGTH;

    proposal = new FormControl(this.run.proposal ?? '', { nonNullable: true });
    private _savedProposal = this.run.proposal ?? '';
    private _saved = false;
    saving = false;
    downloading = false;

    get dirty() {
        return (this.proposal.value ?? '').trim() !== this._savedProposal;
    }

    override ngOnInit(): void {
        if (!this.canUpdate) this.proposal.disable();
    }

    close() {
        this._ref.close(this._saved);
    }

    save() {
        const proposal = (this.proposal.value ?? '').trim();
        this.saving = true;
        this._integrityCheckService
            .saveProposal(this.run.id, proposal || null)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đã lưu đề xuất khắc phục')) return;
                this._savedProposal = proposal;
                this._saved = true;
            });
    }

    // Lỗi từ BE đến dưới dạng JSON ApiResponse trong blob
    download() {
        this.downloading = true;
        this._integrityCheckService
            .downloadReport(this.run.id)
            .pipe(
                finalize(() => (this.downloading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (res) => {
                const blob = res.body;
                if (!blob) return;
                if (blob.type.includes('pdf')) {
                    Utils.makeDownload(res, this._integrityCheckService.reportUrl(this.run.id), blob.type, `BienBanKiemTra_${this.run.id}.pdf`);
                    return;
                }
                try {
                    this.isResponseSucceed(JSON.parse(await blob.text()) as IBaseResponse);
                } catch {
                    this.messageError('Không dựng được biên bản');
                }
            });
    }
}
