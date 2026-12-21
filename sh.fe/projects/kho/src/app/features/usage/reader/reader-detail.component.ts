import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, IBaseResponse, ITableBadge, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { finalize, Observable } from 'rxjs';
import { IReaderDetail } from '@/models/reader.model';
import { ReaderService } from '@/services/reader.service';
import { SharedService } from '@/services/shared.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { READER_MAX_LENGTH, READER_ORGANIZATION_EXTERNAL, READER_ORGANIZATION_SCOPES, READER_STATUS, READER_STATUSES, USAGE_READER_URL } from '@/shared/constants/usage.constants';

// Chi tiết độc giả: Duyệt chốt trục Nội bộ / Bên ngoài và cấp tài khoản; trục Trong nước / Nước ngoài suy từ quốc tịch nên chỉ hiện
@Component({
    selector: 'app-reader-detail',
    imports: [SharedImports, PageHeader, StatusBadge, DialogModule, RadioButtonModule, AppInputTextComponent],
    templateUrl: './reader-detail.component.html',
})
export class ReaderDetailComponent extends BaseComponent {
    private readonly _readerService = inject(ReaderService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canApprove = this._sharedService.isGranted(PermissionConstants.FUNCTION_READER_APPROVE);
    readonly organizationScopes = READER_ORGANIZATION_SCOPES;
    readonly reasonMaxLength = READER_MAX_LENGTH.REASON;

    breadcrumbs: MenuItem[] = [];
    reader: IReaderDetail | null = null;
    statusBadge: ITableBadge | null = null;
    notFound = false;
    saving = false;

    approveVisible = false;
    scopeVisible = false;
    rejectVisible = false;
    organizationScope = READER_ORGANIZATION_EXTERNAL;
    readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(READER_MAX_LENGTH.REASON)] });

    get isPending() {
        return this.reader?.status === READER_STATUS.PENDING;
    }

    get isApproved() {
        return this.reader?.status === READER_STATUS.APPROVED;
    }

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('id'))));
    }

    back() {
        this.router.navigateByUrl(USAGE_READER_URL);
    }

    openAttachment() {
        if (!this.reader) return;
        this._readerService
            .findAttachmentUrl(this.reader.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) window.open(res.data, '_blank', 'noopener');
            });
    }

    openApprove() {
        this.organizationScope = READER_ORGANIZATION_EXTERNAL;
        this.approveVisible = true;
    }

    openScope() {
        this.organizationScope = this.reader!.organizationScope;
        this.scopeVisible = true;
    }

    openReject() {
        this.reason.reset('');
        this.rejectVisible = true;
    }

    approve() {
        const reader = this.reader!;
        this.save(this._readerService.approve(reader.id, this.organizationScope), 'Đã duyệt, tài khoản đã gửi qua thư điện tử', () => (this.approveVisible = false));
    }

    // API sửa nhận đủ thông tin khai: gửi lại thông tin cũ, chỉ đổi trục
    saveScope() {
        const reader = this.reader!;
        this.save(
            this._readerService.update(reader.id, {
                fullName: reader.fullName,
                birthDate: reader.birthDate,
                isVietnamese: reader.isVietnamese,
                nationalityName: reader.isVietnamese ? null : reader.nationalityName,
                identityNo: reader.identityNo,
                email: reader.email,
                phoneNumber: reader.phoneNumber,
                address: reader.address,
                organization: reader.organization,
                priorityNote: reader.priorityNote,
                researchTopic: reader.researchTopic,
                note: reader.note,
                organizationScope: this.organizationScope,
            }),
            'Đã lưu',
            () => (this.scopeVisible = false),
        );
    }

    reject() {
        if (this.reason.invalid || !this.reason.value.trim()) {
            this.reason.markAsTouched();
            this.messageWarning('Nhập lý do từ chối');
            return;
        }
        this.save(this._readerService.reject(this.reader!.id, this.reason.value.trim()), 'Đã từ chối, lý do đã gửi qua thư điện tử', () => (this.rejectVisible = false));
    }

    // Lỗi gửi thư thì BE vẫn lưu kết quả xét nên luôn nạp lại
    private save(request: Observable<IBaseResponse>, successMessage: string, close: () => void) {
        this.saving = true;
        request
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (this.isResponseSucceed(res, true, successMessage)) close();
                    this.load(this.reader!.id);
                },
                error: () => this.load(this.reader!.id),
            });
    }

    private load(id: number) {
        this.loading = true;
        this._readerService
            .findById(id)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.notFound = true;
                    return;
                }
                this.reader = res.data;
                this.statusBadge = findBadge(READER_STATUSES, res.data.status);
                this.breadcrumbs = [{ label: 'Khai thác' }, { label: 'Độc giả', routerLink: USAGE_READER_URL }, { label: res.data.fullName }];
            });
    }
}
