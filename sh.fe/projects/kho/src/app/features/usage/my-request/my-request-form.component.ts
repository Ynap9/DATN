import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, IBaseResponseWithData, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { finalize, Observable } from 'rxjs';
import { ICreateUsageRequestItem, ICreateUsageRequestResult, IUsageCartItem, IUsageInfoCatalogField } from '@/models/usage-request.model';
import { UsageCartKind, UsageCartService } from '@/services/usage-cart.service';
import { UsageInfoService } from '@/services/usage-info.service';
import { UsageRequestService } from '@/services/usage-request.service';
import {
    AUTH_TYPE,
    AUTH_TYPES,
    COPY_FORMAT,
    COPY_FORMATS,
    DELIVERY_METHOD,
    DELIVERY_METHODS,
    INFO_FORM,
    INFO_FORMS,
    REQUEST_EVIDENCE_ACCEPT,
    REQUEST_EVIDENCE_MAX_BYTES,
    REQUEST_KIND,
    REQUEST_MAX_LENGTH,
    USAGE_MY_REQUEST_URL,
    USAGE_SEARCH_URL,
} from '@/shared/constants/usage.constants';

type CopyRow = IUsageCartItem & { fromPage: number | null; toPage: number | null; copyFormat: number; authType: number };

const TITLES: Record<number, string> = {
    [REQUEST_KIND.READ]: 'Phiếu yêu cầu đọc tài liệu',
    [REQUEST_KIND.COPY]: 'Phiếu yêu cầu sao tài liệu',
    [REQUEST_KIND.INFO]: 'Phiếu yêu cầu cung cấp thông tin',
};

// Lập phiếu (TT05 Đ35.3–5, Đ38.3, Đ44; TT06 PL VII): phiếu Đọc / Sao lấy dòng từ giỏ phiếu đang lập, phiếu cung cấp thông tin khai chủ đề
// và hình thức. Gửi xong mới xoá giỏ, lỗi thì giữ để sửa
@Component({
    selector: 'app-my-request-form',
    imports: [SharedImports, PageHeader, AppInputTextComponent, AppSelectComponent, SelectModule, InputNumberModule, CheckboxModule],
    templateUrl: './my-request-form.component.html',
})
export class MyRequestFormComponent extends BaseComponent {
    private readonly _usageRequestService = inject(UsageRequestService);
    private readonly _usageInfoService = inject(UsageInfoService);
    private readonly _cartService = inject(UsageCartService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly kinds = REQUEST_KIND;
    readonly infoForms = INFO_FORMS;
    readonly deliveryMethods = DELIVERY_METHODS;
    readonly copyFormats = COPY_FORMATS;
    readonly authTypes = AUTH_TYPES;
    readonly maxLength = REQUEST_MAX_LENGTH;
    readonly evidenceAccept = REQUEST_EVIDENCE_ACCEPT;
    readonly authDip = AUTH_TYPE.DIP;

    kind: number = REQUEST_KIND.READ;
    title = '';
    breadcrumbs: MenuItem[] = [];
    readRows: IUsageCartItem[] = [];
    copyRows: CopyRow[] = [];
    evidence: File | null = null;
    catalogFields: IUsageInfoCatalogField[] = [];
    maxCatalogFields = 0;
    selectedFields: string[] = [];
    relatedDossiers: IUsageCartItem[] = [];
    selectedDossierIds: number[] = [];
    saving = false;

    override form = new FormGroup({
        infoForm: new FormControl<number>(INFO_FORM.CATALOG, { nonNullable: true }),
        topic: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.INFO_TOPIC)] }),
        description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.INFO_DESCRIPTION)] }),
        purpose: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(REQUEST_MAX_LENGTH.PURPOSE)] }),
        researchTopic: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.RESEARCH_TOPIC)] }),
        deliveryMethod: new FormControl<number>(DELIVERY_METHOD.ACCOUNT, { nonNullable: true }),
        deliveryAddress: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(REQUEST_MAX_LENGTH.DELIVERY_ADDRESS)] }),
    });

    override ValidationMessages: Record<string, Record<string, string>> = {
        purpose: { required: 'Không được bỏ trống' },
        topic: { required: 'Không được bỏ trống' },
        deliveryAddress: { required: 'Nhập địa chỉ nhận' },
    };

    get isInfo() {
        return this.kind === REQUEST_KIND.INFO;
    }

    get isPost() {
        return this.form.controls.deliveryMethod.value === DELIVERY_METHOD.POST;
    }

    get isCatalogForm() {
        return this.form.controls.infoForm.value === INFO_FORM.CATALOG;
    }

    get dossierCount() {
        return this.kind === REQUEST_KIND.COPY ? new Set(this.copyRows.map((row) => row.dossierId)).size : this.readRows.length;
    }

    override ngOnInit(): void {
        const kind = Number(this._activatedRoute.snapshot.queryParamMap.get('kind'));
        this.kind = Object.values(REQUEST_KIND).includes(kind as never) ? kind : REQUEST_KIND.READ;
        this.title = TITLES[this.kind];
        this.breadcrumbs = [{ label: 'Khai thác' }, { label: 'Phiếu của tôi', routerLink: USAGE_MY_REQUEST_URL }, { label: 'Phiếu mới' }];
        const cart = this._cartService.cart();
        this.readRows = [...cart.read];
        this.copyRows = cart.copy.map((item) => ({ ...item, fromPage: null, toPage: null, copyFormat: COPY_FORMAT.DIGITAL, authType: AUTH_TYPE.NONE }));
        if (this.isInfo) {
            this.form.controls.topic.addValidators(Validators.required);
            this.relatedDossiers = [...cart.read];
            this._usageInfoService
                .findCatalogFieldOptions()
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res)) return;
                    this.catalogFields = res.data.fields;
                    this.maxCatalogFields = res.data.maxFields;
                });
        }
        this.form.controls.deliveryMethod.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((method) => {
            const control = this.form.controls.deliveryAddress;
            control.setValidators(
                method === DELIVERY_METHOD.POST ? [Validators.required, Validators.maxLength(REQUEST_MAX_LENGTH.DELIVERY_ADDRESS)] : [Validators.maxLength(REQUEST_MAX_LENGTH.DELIVERY_ADDRESS)],
            );
            control.updateValueAndValidity();
        });
    }

    isFieldDisabled(code: string) {
        return !this.selectedFields.includes(code) && this.selectedFields.length >= this.maxCatalogFields;
    }

    // Gói DIP giữ chữ ký gốc (TT05 Đ42.1) nên cấp nguyên văn bản, không chọn trang
    onAuthTypeChange(row: CopyRow) {
        if (row.authType === AUTH_TYPE.DIP) {
            row.fromPage = null;
            row.toPage = null;
            row.copyFormat = COPY_FORMAT.DIGITAL;
        }
    }

    removeRow(kind: UsageCartKind, row: IUsageCartItem) {
        if (kind === 'read') this.readRows = this.readRows.filter((item) => item !== row);
        else this.copyRows = this.copyRows.filter((item) => item !== row);
    }

    onEvidenceSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0] ?? null;
        input.value = '';
        if (file && file.size > REQUEST_EVIDENCE_MAX_BYTES) {
            this.messageWarning('Tệp bằng chứng quá 10 MB');
            return;
        }
        this.evidence = file;
    }

    openSearch() {
        this.router.navigateByUrl(USAGE_SEARCH_URL);
    }

    cancel() {
        this.router.navigateByUrl(USAGE_MY_REQUEST_URL);
    }

    submit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        const deliveryAddress = value.deliveryAddress.trim() || null;
        let request: Observable<IBaseResponseWithData<ICreateUsageRequestResult>>;
        if (this.isInfo) {
            if (this.isCatalogForm && !this.selectedFields.length) {
                this.messageWarning('Chọn ít nhất một trường tin');
                return;
            }
            request = this._usageInfoService.create({
                infoForm: value.infoForm,
                topic: value.topic.trim(),
                description: value.description.trim() || null,
                purpose: value.purpose.trim(),
                deliveryMethod: value.deliveryMethod,
                deliveryAddress,
                catalogFields: this.isCatalogForm ? this.selectedFields : [],
                dossierIds: this.selectedDossierIds,
            });
        } else {
            const items: ICreateUsageRequestItem[] =
                this.kind === REQUEST_KIND.READ
                    ? this.readRows.map((row) => ({ dossierId: row.dossierId }))
                    : this.copyRows.map((row) => ({
                          documentId: row.documentId,
                          fromPage: row.fromPage,
                          toPage: row.toPage,
                          copyFormat: row.copyFormat,
                          authType: row.authType,
                      }));
            if (!items.length) {
                this.messageWarning('Phiếu chưa có dòng nào');
                return;
            }
            if (this.copyRows.some((row) => (row.fromPage === null) !== (row.toPage === null) || (row.fromPage !== null && row.toPage! < row.fromPage))) {
                this.messageWarning('Từ trang – đến trang phải nhập đủ cặp và đến trang không nhỏ hơn từ trang; để trống cả hai là sao chép cả văn bản');
                return;
            }
            request = this._usageRequestService.create({
                kind: this.kind,
                purpose: value.purpose.trim(),
                researchTopic: value.researchTopic.trim() || null,
                deliveryMethod: value.deliveryMethod,
                deliveryAddress,
                evidence: this.evidence,
                items,
            });
        }
        this.saving = true;
        request
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                if (this.kind === REQUEST_KIND.READ) this._cartService.clear('read');
                if (this.kind === REQUEST_KIND.COPY) this._cartService.clear('copy');
                this.messageSuccess(`Đã gửi phiếu ${res.data.code}, hạn xét ${Utils.formatDateView(res.data.deadline)}`);
                this.router.navigate([USAGE_MY_REQUEST_URL, res.data.id]);
            });
    }
}
