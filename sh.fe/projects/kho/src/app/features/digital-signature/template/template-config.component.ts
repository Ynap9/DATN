import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MenuItem } from 'primeng/api';
import { AppInputNumberComponent, AppSelectComponent, BaseComponent, SharedImports, PageHeader } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { ColorPickerModule } from 'primeng/colorpicker';
import { SliderModule } from 'primeng/slider';
import { finalize } from 'rxjs';
import { DownloadService } from '@/core/http/download.service';
import { ITemplatePosition, IViewTemplateDetail } from '@/models/template.model';
import { SharedService } from '@/services/shared.service';
import { TemplateService } from '@/services/template.service';
import {
    TEMPLATE_COPY_TEXT,
    fixedSignaturePosition,
    isFixedSignatureKind,
    TEMPLATE_DEFAULT_FONT,
    TEMPLATE_FONTS,
    TEMPLATE_IMAGE_ACCEPT,
    TEMPLATE_IMAGE_MAX_BYTES,
    TEMPLATE_KIND,
    TEMPLATE_POSITION_KIND,
    TEMPLATE_URL,
} from '@/shared/constants/digital-signature.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';
import { TemplatePageCanvasComponent } from './template-page-canvas/template-page-canvas.component';

type ImageKind = typeof TEMPLATE_POSITION_KIND.STAMP | typeof TEMPLATE_POSITION_KIND.WET_SIGNATURE;

@Component({
    selector: 'app-template-config',
    imports: [SharedImports, PageHeader, TemplatePageCanvasComponent, AppSelectComponent, AppInputNumberComponent, SliderModule, CheckboxModule, ColorPickerModule],
    templateUrl: './template-config.component.html',
    styleUrl: './template-config.component.scss',
})
export class TemplateConfigComponent extends BaseComponent {
    private readonly _templateService = inject(TemplateService);
    private readonly _downloadService = inject(DownloadService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _templateId = Number(this._activatedRoute.snapshot.paramMap.get('id'));

    private readonly _sharedService = inject(SharedService);
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_TEMPLATE_UPDATE) || this._sharedService.isGranted(PermissionConstants.FUNCTION_SYSTEM_SIGN);
    readonly kind = TEMPLATE_POSITION_KIND;
    readonly fontOptions = TEMPLATE_FONTS.map((font) => ({ label: font, value: font }));
    readonly imageAccept = TEMPLATE_IMAGE_ACCEPT;
    get signatureText() {
        return this.isCopy ? TEMPLATE_COPY_TEXT : 'Nguyễn Văn An';
    }

    readonly signatureSample = '2026-12-02T10:15:30+07:00';
    lockedPositions: ITemplatePosition[] = [];

    breadcrumbs: MenuItem[] = [{ label: 'Ký số' }, { label: 'Mẫu chữ ký', routerLink: TEMPLATE_URL }, { label: 'Cấu hình' }];
    template: IViewTemplateDetail | null = null;
    submitting = false;

    signingReason = '';
    signingLocation = '';
    isShowDigitalSignature = true;
    isDigitalSignatureInImage = false;
    allowSigningSignedPdf = false;
    digitalSignatureColor = '#000000';
    digitalSignatureFont = TEMPLATE_DEFAULT_FONT;
    digitalSignatureFontSize = 10;
    stampIntensity = 140;
    wetSignatureIntensity = 140;
    wetSignatureStrokeWidth = 100;
    wetSignatureColor: string | null = null;

    stampUrl: string | null = null;
    wetSignatureUrl: string | null = null;
    private _stampImage: File | null = null;
    private _wetSignatureImage: File | null = null;
    private _isRemoveStamp = false;
    private _isRemoveWetSignature = false;
    private _baseline = '';

    positions: ITemplatePosition[] = [];
    pageCount = 0;
    pdfData: ArrayBuffer | null = null;
    pdfName = 'File PDF mẫu của hệ thống';
    pdfError: string | null = null;

    get isFixedSignature() {
        return isFixedSignatureKind(this.template?.kind);
    }

    get isCopy() {
        return this.template?.kind === TEMPLATE_KIND.COPY;
    }

    // Có thay đổi so với bản đã lưu: trường, khối, ảnh mới / đã bỏ
    get isDirty() {
        return this._baseline !== '' && this._baseline !== this.snapshot();
    }

    override ngOnInit() {
        this._templateService
            .findById(this._templateId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.router.navigate([TEMPLATE_URL]);
                    return;
                }
                this.applyTemplate(res.data);
            });
        this.loadSampleFile();
    }

    back() {
        this.router.navigate([TEMPLATE_URL]);
    }

    discard() {
        if (this.template) {
            this.applyTemplate(this.template);
        }
    }

    loadSampleFile() {
        const url = this._templateService.sampleFileUrl();
        this._downloadService
            .get(url)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error || !response.body) {
                    this.pdfError = error?.message ?? 'Không tải được file PDF mẫu của hệ thống. Chọn file PDF từ máy.';
                    return;
                }
                this.pdfError = null;
                this.pdfName = 'File PDF mẫu của hệ thống';
                this.pdfData = await response.body.arrayBuffer();
            });
    }

    async onPdfSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        this.pdfError = null;
        this.pdfName = file.name;
        this.pdfData = await file.arrayBuffer();
    }

    // p-colorpicker trả hex không có '#', máy chủ và bản xem trước đều cần dạng #RRGGBB
    toColor(value: string | null | undefined) {
        return value ? (value.startsWith('#') ? value : '#' + value).toLowerCase() : null;
    }

    // Kéo mẫu từ khay: loại khối đi theo dataTransfer, trang PDF nhận khi thả
    onPaletteDragStart(event: DragEvent, kind: number) {
        event.dataTransfer?.setData('text/plain', String(kind));
        if (event.dataTransfer) {
            event.dataTransfer.effectAllowed = 'copy';
        }
    }

    onImageSelected(event: Event, kind: ImageKind) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        if (!/\.(png|jpe?g)$/i.test(file.name) || file.size === 0 || file.size > TEMPLATE_IMAGE_MAX_BYTES) {
            this.messageError('Chỉ nhận ảnh PNG hoặc JPEG, tối đa 5 MB.');
            return;
        }
        this.releaseImageUrl(kind);
        const url = URL.createObjectURL(file);
        if (kind === TEMPLATE_POSITION_KIND.STAMP) {
            this._stampImage = file;
            this._isRemoveStamp = false;
            this.stampUrl = url;
        } else {
            this._wetSignatureImage = file;
            this._isRemoveWetSignature = false;
            this.wetSignatureUrl = url;
        }
    }

    removeImage(kind: ImageKind) {
        this.releaseImageUrl(kind);
        if (kind === TEMPLATE_POSITION_KIND.STAMP) {
            this._stampImage = null;
            this._isRemoveStamp = true;
            this.stampUrl = null;
        } else {
            this._wetSignatureImage = null;
            this._isRemoveWetSignature = true;
            this.wetSignatureUrl = null;
        }
        // Khối của ảnh đã bỏ không còn nghĩa
        this.positions = this.positions.filter((position) => position.kind !== kind);
    }

    // PUT config ghi đè toàn bộ: luôn gửi đủ trường; mẫu TT05 không gửi khối chữ ký số vì máy chủ tự đặt
    save() {
        this.submitting = true;
        this._templateService
            .updateConfig(this._templateId, {
                signingReason: this.signingReason.trim() || null,
                signingLocation: this.signingLocation.trim() || null,
                isShowDigitalSignature: this.isShowDigitalSignature,
                isDigitalSignatureInImage: this.isDigitalSignatureInImage,
                allowSigningSignedPdf: this.allowSigningSignedPdf,
                stampIntensity: this.stampIntensity,
                wetSignatureIntensity: this.wetSignatureIntensity,
                wetSignatureStrokeWidth: this.wetSignatureStrokeWidth,
                digitalSignatureColor: this.digitalSignatureColor,
                wetSignatureColor: this.wetSignatureColor,
                digitalSignatureFont: this.digitalSignatureFont,
                digitalSignatureFontSize: this.digitalSignatureFontSize,
                stampImage: this._stampImage,
                wetSignatureImage: this._wetSignatureImage,
                isRemoveStampImage: this._isRemoveStamp,
                isRemoveWetSignatureImage: this._isRemoveWetSignature,
                positions: this.isFixedSignature ? this.positions.filter((position) => position.kind !== TEMPLATE_POSITION_KIND.DIGITAL_SIGNATURE) : this.positions,
            })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu cấu hình mẫu chữ ký')) {
                    this.applyTemplate(res.data);
                }
            });
    }

    private applyTemplate(template: IViewTemplateDetail) {
        this.template = template;
        this.breadcrumbs = [{ label: 'Ký số' }, { label: 'Mẫu chữ ký', routerLink: TEMPLATE_URL }, { label: template.name }];
        this.signingReason = template.signingReason ?? '';
        this.signingLocation = template.signingLocation ?? '';
        this.isShowDigitalSignature = template.isShowDigitalSignature;
        this.isDigitalSignatureInImage = template.isDigitalSignatureInImage;
        this.allowSigningSignedPdf = template.allowSigningSignedPdf;
        this.digitalSignatureColor = template.digitalSignatureColor;
        this.digitalSignatureFont = template.digitalSignatureFont;
        this.digitalSignatureFontSize = template.digitalSignatureFontSize;
        this.stampIntensity = template.stampIntensity;
        this.wetSignatureIntensity = template.wetSignatureIntensity;
        this.wetSignatureStrokeWidth = template.wetSignatureStrokeWidth;
        this.wetSignatureColor = template.wetSignatureColor;
        this.releaseImageUrl(TEMPLATE_POSITION_KIND.STAMP);
        this.releaseImageUrl(TEMPLATE_POSITION_KIND.WET_SIGNATURE);
        this.stampUrl = template.stampImageUrl;
        this.wetSignatureUrl = template.wetSignatureImageUrl;
        this._stampImage = null;
        this._wetSignatureImage = null;
        this._isRemoveStamp = false;
        this._isRemoveWetSignature = false;
        this.lockedPositions = isFixedSignatureKind(template.kind) ? [{ kind: TEMPLATE_POSITION_KIND.DIGITAL_SIGNATURE, ...fixedSignaturePosition(template.kind) }] : [];
        this.positions = template.positions.filter((position) => !(isFixedSignatureKind(template.kind) && position.kind === TEMPLATE_POSITION_KIND.DIGITAL_SIGNATURE));
        this._baseline = this.snapshot();
    }

    private snapshot() {
        return JSON.stringify([
            this.signingReason,
            this.signingLocation,
            this.isShowDigitalSignature,
            this.isDigitalSignatureInImage,
            this.allowSigningSignedPdf,
            this.digitalSignatureColor,
            this.digitalSignatureFont,
            this.digitalSignatureFontSize,
            this.stampIntensity,
            this.wetSignatureIntensity,
            this.wetSignatureStrokeWidth,
            this.wetSignatureColor,
            this.positions,
            this._stampImage?.name,
            this._wetSignatureImage?.name,
            this._isRemoveStamp,
            this._isRemoveWetSignature,
        ]);
    }

    // Chỉ thu hồi URL tạm do chính màn này tạo (blob:), không đụng URL ảnh đã lưu
    private releaseImageUrl(kind: ImageKind) {
        const url = kind === TEMPLATE_POSITION_KIND.STAMP ? this.stampUrl : this.wetSignatureUrl;
        if (url?.startsWith('blob:')) {
            URL.revokeObjectURL(url);
        }
    }
}
