import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IArchiveDocumentVersion } from '@/models/archive-signature-check.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { ArchiveSignatureCheckService } from '@/services/archive-signature-check.service';
import { openPdfDialog } from '@/shared/components/pdf-dialog/pdf-dialog.component';
import { shortSha } from '@/shared/constants/archive.constants';
import { formatFileSize } from '@/shared/utils/file-size';

// Hộp Phiên bản: tệp hiện hành và các tệp cũ được giữ khi ký số / ký lại / gia hạn dấu thời gian, mới nhất trước; mỗi dòng xem được PDF
@Component({
    selector: 'app-document-version-dialog',
    imports: [SharedImports],
    template: `
        <div class="flex flex-col gap-4">
            <div class="text-sm text-muted-color">{{ docId }} · {{ versions.length }} phiên bản</div>
            <div class="max-h-[60vh] overflow-auto">
                <table class="w-full text-sm">
                    <thead class="text-left text-xs text-muted-color">
                        <tr>
                            <th class="py-2 pr-3 font-medium">Phiên bản</th>
                            <th class="py-2 pr-3 font-medium">Lý do</th>
                            <th class="py-2 pr-3 font-medium">Ngày</th>
                            <th class="py-2 pr-3 font-medium">Người</th>
                            <th class="py-2 pr-3 text-right font-medium">Dung lượng</th>
                            <th class="py-2 pr-3 font-medium">SHA-256</th>
                            <th class="w-10"></th>
                        </tr>
                    </thead>
                    <tbody>
                        @for (version of versions; track version.versionNo) {
                            <tr class="border-t border-[var(--app-line)]">
                                <td class="py-1.5 pr-3 font-semibold whitespace-nowrap">
                                    v{{ version.versionNo }}{{ version.isCurrent ? ' · hiện hành' : '' }}
                                </td>
                                <td class="py-1.5 pr-3">{{ version.reasonName ?? '—' }}</td>
                                <td class="py-1.5 pr-3 whitespace-nowrap">{{ version.createdDate | date: 'dd/MM/yyyy HH:mm' }}</td>
                                <td class="py-1.5 pr-3">{{ version.createdByName ?? 'Hệ thống' }}</td>
                                <td class="py-1.5 pr-3 text-right whitespace-nowrap">{{ formatFileSize(version.fileSize) }}</td>
                                <td class="py-1.5 pr-3 font-mono whitespace-nowrap" [pTooltip]="version.sha256" tooltipPosition="top">
                                    {{ shortSha(version.sha256) }}
                                </td>
                                <td class="py-1.5 text-right">
                                    <p-button
                                        icon="pi pi-file-pdf"
                                        severity="secondary"
                                        [text]="true"
                                        size="small"
                                        [ariaLabel]="'Xem PDF phiên bản ' + version.versionNo"
                                        pTooltip="Xem PDF"
                                        tooltipPosition="left"
                                        (onClick)="view(version)"
                                    />
                                </td>
                            </tr>
                        } @empty {
                            @if (loading) {
                                <tr>
                                    <td colspan="7" class="py-4 text-center text-muted-color">
                                        <i class="pi pi-spin pi-spinner mr-2"></i>Đang tải
                                    </td>
                                </tr>
                            }
                        }
                    </tbody>
                </table>
            </div>
            <div class="flex justify-end">
                <p-button label="Đóng" severity="secondary" [outlined]="true" (onClick)="close()" />
            </div>
        </div>
    `,
})
export class DocumentVersionDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _signatureCheckService = inject(ArchiveSignatureCheckService);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly documentId: number = this._config.data.documentId;
    readonly docId: string = this._config.data.docId;
    readonly formatFileSize = formatFileSize;
    readonly shortSha = shortSha;

    versions: IArchiveDocumentVersion[] = [];

    override ngOnInit(): void {
        this.loading = true;
        this._signatureCheckService
            .findDocumentVersions(this.documentId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.versions = res.data;
            });
    }

    view(version: IArchiveDocumentVersion) {
        const fileUrl$ = version.versionId
            ? this._signatureCheckService.findVersionFileUrl(version.versionId)
            : this._archiveDossierService.findDocumentFileUrl(this.documentId);
        openPdfDialog(this._dialogService, `${this.docId} · v${version.versionNo}`, fileUrl$);
    }

    close() {
        this._ref.close();
    }
}
