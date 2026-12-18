import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { BaseComponent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TextareaModule } from 'primeng/textarea';
import { IArchiveDuplicate, IArchiveDuplicateSide } from '@/models/archive-dossier.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { SharedService } from '@/services/shared.service';
import { ARCHIVE_DECISION_NOTE_MAX_LENGTH, ARCHIVE_DOSSIER_STATUS, ARCHIVE_DOSSIER_STATUSES, ARCHIVE_DOSSIER_URL, findBadge } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';

// So trùng: mục lục hồ sơ đang lưu và hồ sơ mới cạnh nhau, dòng khác tô màu; Tiếp nhận / Không tiếp nhận kèm lý do
@Component({
    selector: 'app-dossier-duplicate',
    imports: [SharedImports, PageHeader, StatusBadge, TextareaModule],
    templateUrl: './dossier-duplicate.component.html',
})
export class DossierDuplicateComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canDecide = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_DUPLICATE);
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;

    dossierId = 0;
    duplicate: IArchiveDuplicate | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Tài liệu lưu trữ' }, { label: 'Hồ sơ lưu trữ', routerLink: ARCHIVE_DOSSIER_URL }, { label: 'Chờ xử lý trùng' }];
    reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });
    deciding = false;

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            this.dossierId = Number(params.get('id'));
            this.load();
        });
    }

    get isPending() {
        return this.duplicate?.new.status === ARCHIVE_DOSSIER_STATUS.PENDING_DUPLICATE;
    }

    get statusBadge() {
        return findBadge(ARCHIVE_DOSSIER_STATUSES, this.duplicate!.new.status);
    }

    get hasReason() {
        return this.reason.valid && this.reason.value.trim().length > 0;
    }

    // "lần nộp 01 · 15/12/2026 · 137 văn bản · 233 trang"
    sideInfo(side: IArchiveDuplicateSide) {
        const parts = [side.accessionNo ? `lần nộp ${String(side.accessionNo).padStart(2, '0')}` : 'chưa cấp số lần nộp'];
        if (side.accessionDate) parts.push(formatDate(side.accessionDate, 'dd/MM/yyyy', 'en-US'));
        parts.push(`${side.documentCount} văn bản`, `${side.totalPage} trang`);
        return parts.join(' · ');
    }

    accept() {
        this.confirmAction(
            {
                header: 'Tiếp nhận hồ sơ mới',
                message: `Hồ sơ mới vào kho và được dựng AIP. Hồ sơ cũ ${this.duplicate?.old?.fileCode ?? ''} sẽ chuyển sang "Xem xét hủy". Tiếp tục?`,
            },
            () => this.decide(true),
        );
    }

    reject() {
        this.confirmDelete({ header: 'Không tiếp nhận', message: 'Hồ sơ mới bị bỏ, lý do ghi vào kết quả lần nộp. Tiếp tục?', acceptLabel: 'Không tiếp nhận' }, () =>
            this.decide(false),
        );
    }

    back() {
        this.router.navigateByUrl(ARCHIVE_DOSSIER_URL);
    }

    private load() {
        this.loading = true;
        this._archiveDossierService
            .findDuplicate(this.dossierId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (this.isResponseSucceed(res)) this.duplicate = res.data;
                },
                error: () => (this.loading = false),
            });
    }

    // Quyết xong quay về danh sách
    private decide(accept: boolean) {
        this.deciding = true;
        this._archiveDossierService
            .decideDuplicate(this.dossierId, { accept, reason: this.reason.value.trim() })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.deciding = false;
                    if (this.isResponseSucceed(res, true, accept ? 'Đã tiếp nhận hồ sơ mới' : 'Đã không tiếp nhận hồ sơ mới')) this.back();
                },
                error: () => (this.deciding = false),
            });
    }
}
