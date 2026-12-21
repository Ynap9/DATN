import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { RadioButtonModule } from 'primeng/radiobutton';
import { ToastModule } from 'primeng/toast';
import { finalize } from 'rxjs';
import { ReaderService } from '@/services/reader.service';
import { READER_ATTACHMENT_ACCEPT, READER_ATTACHMENT_MAX_BYTES, READER_IDENTITY_NO_PATTERN, READER_MAX_LENGTH } from '@/shared/constants/usage.constants';

// Độc giả tự đăng ký, không cần đăng nhập (TT05 Đ35.2, TT06 PL V); viên chức duyệt rồi tài khoản gửi qua thư
@Component({
    selector: 'app-reader-register',
    imports: [SharedImports, ToastModule, RadioButtonModule, AppInputTextComponent, AppCalendarComponent],
    templateUrl: './reader-register.component.html',
    styleUrls: ['../login/login.component.scss', './reader-register.component.scss'],
})
export class ReaderRegisterComponent extends BaseComponent {
    private readonly _readerService = inject(ReaderService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly maxLength = READER_MAX_LENGTH;
    readonly attachmentAccept = READER_ATTACHMENT_ACCEPT;
    readonly maxBirthDate = new Date();

    override form = new FormGroup({
        fullName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(READER_MAX_LENGTH.FULL_NAME)] }),
        birthDate: new FormControl<string | null>(null),
        isVietnamese: new FormControl(true, { nonNullable: true }),
        nationalityName: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.NATIONALITY_NAME)] }),
        identityNo: new FormControl('', {
            nonNullable: true,
            validators: [Validators.required, Validators.maxLength(READER_MAX_LENGTH.IDENTITY_NO), Validators.pattern(READER_IDENTITY_NO_PATTERN)],
        }),
        email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email, Validators.maxLength(READER_MAX_LENGTH.EMAIL)] }),
        phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.PHONE)] }),
        address: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.ADDRESS)] }),
        organization: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.ORGANIZATION)] }),
        priorityNote: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.PRIORITY_NOTE)] }),
        researchTopic: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.RESEARCH_TOPIC)] }),
        note: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(READER_MAX_LENGTH.NOTE)] }),
    });

    override ValidationMessages: Record<string, Record<string, string>> = {
        fullName: { required: 'Không được bỏ trống' },
        nationalityName: { required: 'Nhập tên nước' },
        identityNo: { required: 'Không được bỏ trống', pattern: 'Chỉ gồm chữ và số, không dấu cách' },
        email: { required: 'Không được bỏ trống', email: 'Thư điện tử không đúng định dạng' },
    };

    attachment: File | null = null;
    submitted = false;
    submittedEmail = '';

    override ngOnInit(): void {
        this.form.controls.isVietnamese.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((isVietnamese) => {
            const control = this.form.controls.nationalityName;
            control.setValidators(isVietnamese ? [Validators.maxLength(READER_MAX_LENGTH.NATIONALITY_NAME)] : [Validators.required, Validators.maxLength(READER_MAX_LENGTH.NATIONALITY_NAME)]);
            if (isVietnamese) control.setValue('');
            control.updateValueAndValidity();
        });
    }

    onAttachmentSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0] ?? null;
        input.value = '';
        if (file && file.size > READER_ATTACHMENT_MAX_BYTES) {
            this.messageWarning('Tệp kèm theo quá 10 MB');
            return;
        }
        this.attachment = file;
    }

    removeAttachment() {
        this.attachment = null;
    }

    submit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        this.loading = true;
        this._readerService
            .register(
                {
                    ...value,
                    nationalityName: value.isVietnamese ? null : value.nationalityName.trim(),
                    identityNo: value.identityNo.trim(),
                    email: value.email.trim(),
                },
                this.attachment,
            )
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.submittedEmail = value.email.trim();
                this.submitted = true;
            });
    }

    openLogin() {
        this.router.navigateByUrl('/auth/login');
    }
}
