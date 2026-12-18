import { Component, DestroyRef, HostListener, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, IBaseResponse, PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { finalize } from 'rxjs';
import { IViewFormTemplateDetail } from '@/models/form-template.model';
import { FormTemplateService } from '@/services/form-template.service';
import { SharedService } from '@/services/shared.service';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';
import { FORM_TEMPLATE_URL, FORM_TEXT_MAX_LENGTH } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { IHasUnsavedChanges } from '../unsaved-changes.guard';

// Đợi tab xem trước nạp xong PDF rồi mới thu hồi URL blob
const BLOB_URL_LIFETIME_MS = 60_000;

// Ô chỉ có khoảng trắng coi như trống (BE cắt khoảng trắng rồi mới kiểm, trả 4303)
const notBlankValidator = (control: AbstractControl): ValidationErrors | null => ((control.value ?? '').trim() ? null : { required: true });

// Sửa ô chữ của biểu mẫu: khung giữa dựng lại PDF (chưa có số liệu, in {{TenTruong}}) mỗi khi rời một ô đã đổi;
// "Xem trước PDF" mở tab mới với dữ liệu mẫu. Người chỉ có quyền xem thấy ô chỉ đọc
@Component({
    selector: 'app-form-template-editor',
    imports: [SharedImports, PageHeader, AppInputTextComponent, PdfViewerComponent],
    templateUrl: './form-template-editor.component.html',
})
export class FormTemplateEditorComponent extends BaseComponent implements IHasUnsavedChanges {
    private readonly _formTemplateService = inject(FormTemplateService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_FORM_TEMPLATE_UPDATE);
    readonly maxLength = FORM_TEXT_MAX_LENGTH;
    readonly code = this._activatedRoute.snapshot.paramMap.get('code') ?? '';

    template: IViewFormTemplateDetail | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Biểu mẫu', routerLink: FORM_TEMPLATE_URL }];
    override form = new FormGroup<Record<string, FormControl<string>>>({});
    pdf: ArrayBuffer | null = null;
    rendering = false;
    saving = false;
    private _savedValues: Record<string, string> = {};
    private _renderedValues: Record<string, string> = {};
    private _renderToken = 0;

    override ngOnInit(): void {
        this.load();
    }

    get dirty() {
        return this.changed(this._savedValues);
    }

    load() {
        this.loading = true;
        this._formTemplateService
            .findByCode(this.code)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) {
                        this.router.navigate([FORM_TEMPLATE_URL]);
                        return;
                    }
                    this.template = res.data;
                    this.breadcrumbs = [...this.breadcrumbs.slice(0, 2), { label: res.data.code }];
                    this.form = new FormGroup<Record<string, FormControl<string>>>({});
                    for (const field of res.data.textFields) {
                        this.form.addControl(
                            field.key,
                            new FormControl({ value: field.value, disabled: !this.canUpdate }, { nonNullable: true, validators: [notBlankValidator, Validators.maxLength(FORM_TEXT_MAX_LENGTH)] }),
                        );
                    }
                    this._savedValues = this.values();
                    this.renderPreview();
                },
                // Lỗi HTTP (mất quyền, 5xx) cũng quay về danh sách, không để màn trắng
                error: () => this.router.navigate([FORM_TEMPLATE_URL]),
            });
    }

    // Rời ô mà nội dung khác lần dựng trước thì dựng lại; ô trống vẫn dựng để thấy {{khoá}}
    onFieldBlur() {
        if (this.changed(this._renderedValues)) {
            this.renderPreview();
        }
    }

    // Chỉ nhận kết quả của lần dựng mới nhất; lần cũ về sau không được đè PDF đang hiện
    renderPreview() {
        const textValues = this.values();
        const token = ++this._renderToken;
        this.rendering = true;
        this._formTemplateService
            .preview(this.code, { textValues, withSampleData: false })
            .pipe(
                finalize(() => {
                    if (token === this._renderToken) this.rendering = false;
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (blob) => {
                if (token !== this._renderToken) return;
                // Kiểm lại sau mỗi await: lần dựng mới hơn có thể đã xong trong lúc chờ
                if (!(await this.isPdf(blob)) || token !== this._renderToken) return;
                const pdf = await blob.arrayBuffer();
                if (token !== this._renderToken) return;
                this._renderedValues = textValues;
                this.pdf = pdf;
            });
    }

    // Mở tab trước khi gọi API để trình duyệt không chặn cửa sổ bật lên
    openSamplePreview() {
        const tab = window.open('', '_blank');
        this._formTemplateService
            .preview(this.code, { textValues: this.values(), withSampleData: true })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: async (blob) => {
                    if (await this.isPdf(blob)) {
                        const url = URL.createObjectURL(blob);
                        tab?.location.replace(url);
                        // Tab đã nạp xong PDF thì trả bộ nhớ của blob
                        setTimeout(() => URL.revokeObjectURL(url), BLOB_URL_LIFETIME_MS);
                    } else {
                        tab?.close();
                    }
                },
                error: () => tab?.close(),
            });
    }

    save() {
        this.form.markAllAsTouched();
        if (this.form.invalid) {
            this.messageWarning(`Các ô chữ không được để trống và tối đa ${FORM_TEXT_MAX_LENGTH} ký tự`);
            return;
        }
        const textValues = this.values();
        this.saving = true;
        this._formTemplateService
            .updateTexts(this.code, { textValues })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu ô chữ biểu mẫu')) {
                    this._savedValues = textValues;
                    this.form.markAsPristine();
                    this.refreshModifiedDate();
                }
            });
    }

    // Ngày cập nhật lấy lại từ BE (giờ Việt Nam), không lấy giờ máy khách
    private refreshModifiedDate() {
        this._formTemplateService
            .findByCode(this.code)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.template && this.isResponseSucceed(res, false)) this.template.modifiedDate = res.data.modifiedDate;
            });
    }

    canDeactivate(): boolean | Promise<boolean> {
        if (!this.dirty) return true;
        return new Promise((resolve) =>
            this._confirmationService.confirm({
                header: 'Bỏ thay đổi?',
                message: 'Các ô chữ đã sửa chưa được lưu. Rời trang sẽ bỏ các thay đổi này.',
                icon: 'pi pi-exclamation-triangle',
                closable: true,
                closeOnEscape: true,
                rejectButtonProps: { label: 'Ở lại', severity: 'secondary', outlined: true },
                acceptButtonProps: { label: 'Bỏ thay đổi', severity: 'danger' },
                accept: () => resolve(true),
                reject: () => resolve(false),
            }),
        );
    }

    // Đóng tab / tải lại trang khi còn thay đổi chưa lưu thì trình duyệt tự hỏi
    @HostListener('window:beforeunload', ['$event'])
    onBeforeUnload(event: BeforeUnloadEvent) {
        if (this.dirty) event.preventDefault();
    }

    private values(): Record<string, string> {
        return Object.fromEntries(Object.entries(this.form.getRawValue()).map(([key, value]) => [key, (value ?? '').trim()]));
    }

    private changed(base: Record<string, string>) {
        const current = this.values();
        return Object.keys(current).some((key) => current[key] !== (base[key] ?? ''));
    }

    // Lỗi từ BE đến dưới dạng JSON ApiResponse trong blob
    private async isPdf(blob: Blob) {
        if (blob.type.includes('pdf')) return true;
        try {
            this.isResponseSucceed(JSON.parse(await blob.text()) as IBaseResponse);
        } catch {
            this.messageError('Không dựng được PDF');
        }
        return false;
    }
}
