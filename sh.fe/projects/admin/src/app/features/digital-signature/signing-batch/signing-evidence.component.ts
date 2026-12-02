import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IViewSigningBatch, IViewSigningBatchFile } from '@/models/signing-batch.model';
import { PADES_LEVEL_B_T, PADES_LEVEL_HINT } from '@/shared/constants/digital-signature.constants';

// Hồ sơ bằng chứng của một file đã ký, đọc từ DB mà không mở PDF: người ký, giờ TSA, OCSP, mức PAdES, băm trước / sau
@Component({
    selector: 'app-signing-evidence',
    imports: [ButtonModule],
    template: `
        <div class="flex h-full flex-col gap-4 text-sm">
            <p class="m-0 text-[13px] text-[var(--app-muted)]">{{ file.fileName }} · Lô “{{ batch.signedFolderName || '#' + batch.id }}”</p>

            <div class="flex items-center gap-2.5 rounded-lg border px-3 py-2.5"
                [class]="file.isSignatureValid === false ? 'border-[var(--app-red-line)] bg-[var(--app-red-soft)] text-[var(--app-red)]' : 'border-[#bfe3c8] bg-[var(--app-green-soft)] text-[#1f6b31]'">
                <i class="pi" [class]="file.isSignatureValid === false ? 'pi-times-circle' : 'pi-check-circle'"></i>
                <span><b>{{ file.isSignatureValid === false ? 'Chữ ký không hợp lệ' : 'Chữ ký hợp lệ' }}</b> · mức {{ file.padesLevel || '—' }}</span>
            </div>
            @if (file.padesLevel === lowLevel) {
                <p class="m-0 text-xs text-[var(--app-amber)]">{{ lowLevelHint }}: file có dấu thời gian nhưng chưa nhúng được dữ liệu thu hồi lúc ký.</p>
            }

            <div class="flex flex-col">
                @for (item of timeline; track item.title) {
                    <div class="relative flex gap-3 pb-3.5">
                        <span class="grid size-[22px] flex-none place-items-center rounded-full bg-[var(--app-green-soft)] text-[11px] text-[var(--app-green)]"><i class="pi pi-check"></i></span>
                        <div><b class="block text-[13.5px] font-semibold">{{ item.title }}</b><span class="text-[12.5px] text-[var(--app-muted)]">{{ item.text }}</span></div>
                    </div>
                }
            </div>

            <div>
                <div class="mb-1.5 text-[13px] font-semibold">SHA-256 trước khi ký</div>
                <div class="break-all rounded-md border border-[var(--app-line)] bg-[#f7f9f8] px-2.5 py-2 font-mono text-[11.5px] leading-snug">{{ file.sourceSha256 || '—' }}</div>
            </div>
            <div>
                <div class="mb-1.5 text-[13px] font-semibold">SHA-256 bản đã ký</div>
                <div class="break-all rounded-md border border-[var(--app-line)] bg-[#f7f9f8] px-2.5 py-2 font-mono text-[11.5px] leading-snug">{{ file.signedSha256 || '—' }}</div>
            </div>

            <div class="mt-auto flex justify-end gap-2 border-t border-[var(--app-line)] pt-3.5">
                <button pButton type="button" severity="secondary" [outlined]="true" icon="pi pi-download" label="Tải bản ký" (click)="download()"></button>
                <button pButton type="button" label="Đóng" (click)="close()"></button>
            </div>
        </div>
    `,
    providers: [DatePipe],
})
export class SigningEvidenceComponent {
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _datePipe = inject(DatePipe);

    readonly file: IViewSigningBatchFile = this._config.data.file;
    readonly batch: IViewSigningBatch = this._config.data.batch;
    readonly lowLevel = PADES_LEVEL_B_T;
    readonly lowLevelHint = PADES_LEVEL_HINT;

    readonly timeline = [
        { title: 'Người ký', text: [this.batch.certificateSubject, this.batch.certificateIssuer, this.batch.certificateSerialNumber ? 'serial ' + this.batch.certificateSerialNumber : null].filter(Boolean).join(' · ') || '—' },
        { title: 'Dấu thời gian (TSA)', text: this.format(this.file.timestampedAt) },
        { title: 'Trạng thái chứng thư (OCSP)', text: this.file.ocspProducedAt ? 'Nhúng lúc ' + this.format(this.file.ocspProducedAt) : 'Không nhúng dữ liệu thu hồi' },
    ];

    download() {
        this._config.data.onDownload();
    }

    close() {
        this._ref.close();
    }

    private format(value: string | null) {
        return value ? (this._datePipe.transform(value, 'dd/MM/yyyy HH:mm:ss') ?? '—') : '—';
    }
}
