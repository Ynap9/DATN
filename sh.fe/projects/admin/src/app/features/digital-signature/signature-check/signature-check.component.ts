import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { IDiagnostic, IVerifySignatureResult } from '@/models/signature-tool.model';
import { SignatureToolService } from '@/services/signature-tool.service';
import { BaseComponent } from '@/shared/base/base.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import {
    SIGNATURE_CHECK_ACCEPT,
    SIGNATURE_CONCLUSIONS,
    SIGNATURE_CONDITION_NAMES,
} from '@/shared/constants/digital-signature.constants';
import { SharedImports } from '@/shared/import.shared';
import { ITableBadge } from '@/shared/models/data-table.models';

// Công cụ Admin: kiểm chữ ký của một file PDF bất kỳ (không lưu file) và chẩn đoán dịch vụ ký của máy chủ
@Component({
    selector: 'app-signature-check',
    imports: [SharedImports, PageHeader, DialogModule],
    templateUrl: './signature-check.component.html',
})
export class SignatureCheckComponent extends BaseComponent {
    private readonly _toolService = inject(SignatureToolService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Ký số' }, { label: 'Kiểm tra chữ ký' }];
    readonly accept = SIGNATURE_CHECK_ACCEPT;
    readonly conditionNames = SIGNATURE_CONDITION_NAMES;

    showDiagnostic = false;
    verifying = false;
    dragging = false;
    result: IVerifySignatureResult | null = null;
    diagnostic: IDiagnostic | null = null;

    onFileSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (file) this.verify(file);
    }

    onDrop(event: DragEvent) {
        event.preventDefault();
        this.dragging = false;
        const file = event.dataTransfer?.files?.[0];
        if (file) this.verify(file);
    }

    onDragOver(event: DragEvent) {
        event.preventDefault();
        this.dragging = true;
    }

    verify(file: File) {
        this.verifying = true;
        this.result = null;
        this._toolService
            .verify(file)
            .pipe(
                finalize(() => (this.verifying = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.result = res.data;
                }
            });
    }

    diagnose() {
        this.loading = true;
        this._toolService
            .diagnose()
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.diagnostic = res.data;
                }
            });
    }

    // Mở popup; chỉ tự chạy lần đầu vì hỏi thật OCSP và TSA mất vài giây, lần sau bấm Chạy lại
    openDiagnostic() {
        this.showDiagnostic = true;
        if (!this.diagnostic) this.diagnose();
    }

    // Trạng thái điều kiện: 1 đạt, 2 không đạt, 3 chưa rõ
    conditionTone(status: number): { icon: string; cls: string } {
        if (status === 1) return { icon: 'pi-check-circle', cls: 'text-[var(--app-green)]' };
        if (status === 2) return { icon: 'pi-times-circle', cls: 'text-[var(--app-red)]' };
        return { icon: 'pi-question-circle', cls: 'text-[var(--app-amber)]' };
    }

    // Trạng thái chẩn đoán: 1 bình thường, 2 cần xem lại, 3 lỗi
    diagnosticTone(status: number): { icon: string; cls: string } {
        if (status === 1) return this.conditionTone(1);
        return status === 3 ? this.conditionTone(2) : this.conditionTone(3);
    }

    bannerClass(conclusion: number): string {
        if (conclusion === 1) return 'bg-[var(--app-green-soft)] text-[#1f6b31]';
        if (conclusion === 3) return 'bg-[var(--app-red-soft)] text-[var(--app-red)]';
        return 'bg-[#fff6e5] text-[var(--app-amber)]';
    }

    conclusionBadge(conclusion: number): ITableBadge {
        const item = SIGNATURE_CONCLUSIONS.find((c) => c.value === conclusion);
        return { label: item?.label ?? String(conclusion), tone: item?.tone ?? 'gray' };
    }

    downloadReport() {
        if (!this.result) return;
        const blob = new Blob([JSON.stringify(this.result, null, 2)], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `${this.result.fileName.replace(/\.pdf$/i, '')}-bao-cao-chu-ky.json`;
        anchor.click();
        URL.revokeObjectURL(url);
    }

    formatSize(bytes: number) {
        return bytes >= 1048576 ? `${(bytes / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;
    }
}
