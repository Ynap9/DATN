import { NgClass } from '@angular/common';
import { Component, effect, ElementRef, input, model, OnDestroy, signal, viewChildren } from '@angular/core';
import { GlobalWorkerOptions, getDocument, PDFDocumentLoadingTask, PDFDocumentProxy, RenderTask } from 'pdfjs-dist';
import { ITemplatePosition } from '@/models/template.model';
import { TEMPLATE_POSITION_KIND } from '@/shared/constants/digital-signature.constants';

GlobalWorkerOptions.workerSrc = '/shared/assets/pdf.worker.min.js';

const MIN_RATIO = 0.03;
const PAGE_RENDER_WIDTH = 640;
const REFERENCE_PAGE_WIDTH = 595;

type DragMode = 'move' | 'nw' | 'ne' | 'sw' | 'se';

interface IDragState {
    mode: DragMode;
    index: number;
    startX: number;
    startY: number;
    pageWidth: number;
    pageHeight: number;
    origin: ITemplatePosition;
}

interface IPageView {
    number: number;
    width: number;
    height: number;
}

// Mọi trang PDF xếp dọc trong một khung cuộn; khối chữ ký thả từ khay vào trang, kéo để dời, kéo góc để đổi cỡ.
// Toạ độ là tỉ lệ 0–1 gốc trên-trái của chính trang đó nên khổ giấy nào cũng đặt đúng chỗ
@Component({
    selector: 'app-template-page-canvas',
    imports: [NgClass],
    templateUrl: './template-page-canvas.component.html',
})
export class TemplatePageCanvasComponent implements OnDestroy {
    pdfData = input<ArrayBuffer | null>(null);
    positions = model<ITemplatePosition[]>([]);
    pageCount = model(0);
    stampUrl = input<string | null>(null);
    wetSignatureUrl = input<string | null>(null);
    signatureText = input('');
    // Chỉ in signatureText, không kèm dòng thời gian ký
    signatureOnly = input(false);
    signatureColor = input('#000000');
    signatureFont = input('Times New Roman');
    signatureFontSize = input(10);
    // Khối chữ ký số của mẫu TT05 do máy chủ khoá, chỉ hiện để xem
    lockedPositions = input<ITemplatePosition[]>([]);
    // Chế độ chỉ xem (xem trước lô ký): không kéo, không thả, không xoá khối
    readonly = input(false);
    renderWidth = input(PAGE_RENDER_WIDTH);
    // Chỉ vẽ n trang đầu (0 = mọi trang), để xem trước file dài không phải vẽ hết
    maxPages = input(0);

    readonly kind = TEMPLATE_POSITION_KIND;
    readonly corners: { name: DragMode; style: string }[] = [
        { name: 'nw', style: '-left-[7px] -top-[7px] cursor-nwse-resize' },
        { name: 'ne', style: '-right-[7px] -top-[7px] cursor-nesw-resize' },
        { name: 'sw', style: '-bottom-[7px] -left-[7px] cursor-nesw-resize' },
        { name: 'se', style: '-bottom-[7px] -right-[7px] cursor-nwse-resize' },
    ];
    readonly pages = signal<IPageView[]>([]);
    readonly loading = signal(false);
    readonly loadError = signal<string | null>(null);

    private readonly _canvases = viewChildren<ElementRef<HTMLCanvasElement>>('pageCanvas');
    private _loadingTask: PDFDocumentLoadingTask | null = null;
    private _document: PDFDocumentProxy | null = null;
    private _renderTask: RenderTask | null = null;
    private _renderToken = 0;
    private _drag: IDragState | null = null;

    constructor() {
        effect(() => {
            const data = this.pdfData();
            if (data) {
                this.load(data);
            }
        });
    }

    ngOnDestroy() {
        this._renderToken++;
        this._renderTask?.cancel();
        this._loadingTask?.destroy();
    }

    pagePositions(pageNumber: number) {
        return this.positions()
            .map((position, index) => ({ position, index }))
            .filter((item) => item.position.pageNumber === pageNumber);
    }

    pageLocked(pageNumber: number) {
        return this.lockedPositions().filter((position) => position.pageNumber === pageNumber);
    }

    // Chữ co theo bề rộng trang như máy chủ (cỡ chữ cấu hình tính trên trang rộng 595pt)
    textSize(page: IPageView) {
        return this.signatureFontSize() * (page.width / REFERENCE_PAGE_WIDTH);
    }

    // Khối nằm nửa phải trang thì chữ canh phải, giống cách máy chủ canh dòng chữ ký
    alignRight(position: ITemplatePosition) {
        return position.xRatio + position.widthRatio / 2 > 0.5;
    }

    onDragOver(event: DragEvent) {
        event.preventDefault();
    }

    // Thả khối từ khay: tâm khối rơi đúng chỗ thả, kích thước mặc định của loại khối
    onDrop(event: DragEvent, page: IPageView) {
        event.preventDefault();
        if (this.readonly()) return;
        const kind = Number(event.dataTransfer?.getData('text/plain'));
        if (![TEMPLATE_POSITION_KIND.DIGITAL_SIGNATURE, TEMPLATE_POSITION_KIND.STAMP, TEMPLATE_POSITION_KIND.WET_SIGNATURE].includes(kind as 0 | 1 | 2)) return;
        const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
        const size = this.defaultSize(kind);
        const x = this.clamp((event.clientX - rect.left) / rect.width - size.widthRatio / 2, 0, 1 - size.widthRatio);
        const y = this.clamp((event.clientY - rect.top) / rect.height - size.heightRatio / 2, 0, 1 - size.heightRatio);
        this.positions.update((positions) => [...positions, { kind, pageNumber: page.number, xRatio: x, yRatio: y, ...size }]);
    }

    startDrag(event: PointerEvent, index: number, mode: DragMode, page: IPageView) {
        if (this.readonly()) return;
        event.stopPropagation();
        event.preventDefault();
        (event.target as HTMLElement).setPointerCapture(event.pointerId);
        this._drag = { mode, index, startX: event.clientX, startY: event.clientY, pageWidth: page.width, pageHeight: page.height, origin: { ...this.positions()[index] } };
    }

    onPointerMove(event: PointerEvent) {
        const drag = this._drag;
        if (!drag) return;
        const next = this.applyDrag(drag, (event.clientX - drag.startX) / drag.pageWidth, (event.clientY - drag.startY) / drag.pageHeight);
        this.positions.update((positions) => positions.map((position, index) => (index === drag.index ? next : position)));
    }

    endDrag() {
        this._drag = null;
    }

    remove(index: number) {
        this.positions.update((positions) => positions.filter((_, i) => i !== index));
    }

    private defaultSize(kind: number) {
        if (kind === TEMPLATE_POSITION_KIND.STAMP) return { widthRatio: 0.2, heightRatio: 0.14 };
        if (kind === TEMPLATE_POSITION_KIND.WET_SIGNATURE) return { widthRatio: 0.25, heightRatio: 0.08 };
        return { widthRatio: 0.3, heightRatio: 0.06 };
    }

    private applyDrag(drag: IDragState, dx: number, dy: number): ITemplatePosition {
        const origin = drag.origin;
        if (drag.mode === 'move') {
            return {
                ...origin,
                xRatio: this.clamp(origin.xRatio + dx, 0, 1 - origin.widthRatio),
                yRatio: this.clamp(origin.yRatio + dy, 0, 1 - origin.heightRatio),
            };
        }

        let left = origin.xRatio;
        let top = origin.yRatio;
        let right = origin.xRatio + origin.widthRatio;
        let bottom = origin.yRatio + origin.heightRatio;
        if (drag.mode === 'nw' || drag.mode === 'sw') left = this.clamp(left + dx, 0, right - MIN_RATIO);
        if (drag.mode === 'ne' || drag.mode === 'se') right = this.clamp(right + dx, left + MIN_RATIO, 1);
        if (drag.mode === 'nw' || drag.mode === 'ne') top = this.clamp(top + dy, 0, bottom - MIN_RATIO);
        if (drag.mode === 'sw' || drag.mode === 'se') bottom = this.clamp(bottom + dy, top + MIN_RATIO, 1);
        return { ...origin, xRatio: left, yRatio: top, widthRatio: right - left, heightRatio: bottom - top };
    }

    private clamp(value: number, min: number, max: number) {
        return Math.min(Math.max(value, min), max);
    }

    // Mở file, đo kích thước từng trang rồi vẽ lần lượt để trang đầu hiện sớm
    private async load(data: ArrayBuffer) {
        const token = ++this._renderToken;
        this.loading.set(true);
        this.loadError.set(null);
        this.pages.set([]);
        try {
            this._renderTask?.cancel();
            await this._loadingTask?.destroy();
            // pdf.js chuyển quyền sở hữu buffer sang worker: đưa bản sao để giữ nguyên dữ liệu gốc cho lần mở sau
            this._loadingTask = getDocument({ data: new Uint8Array(data.slice(0)) });
            const document = await this._loadingTask.promise;
            if (token !== this._renderToken) return;
            this._document = document;
            this.pageCount.set(document.numPages);

            const views: IPageView[] = [];
            const renderWidth = this.renderWidth();
            const lastPage = this.maxPages() > 0 ? Math.min(this.maxPages(), document.numPages) : document.numPages;
            for (let number = 1; number <= lastPage; number++) {
                const unscaled = (await document.getPage(number)).getViewport({ scale: 1 });
                const scale = renderWidth / unscaled.width;
                views.push({ number, width: Math.floor(unscaled.width * scale), height: Math.floor(unscaled.height * scale) });
            }
            if (token !== this._renderToken) return;
            this.pages.set(views);
            await new Promise((resolve) => setTimeout(resolve));

            for (const view of views) {
                if (token !== this._renderToken) return;
                const canvas = this._canvases()[view.number - 1]?.nativeElement;
                if (!canvas) continue;
                const page = await document.getPage(view.number);
                const viewport = page.getViewport({ scale: view.width / page.getViewport({ scale: 1 }).width });
                canvas.width = view.width;
                canvas.height = view.height;
                this._renderTask = page.render({ canvas, viewport });
                await this._renderTask.promise;
            }
        } catch (error) {
            if ((error as { name?: string })?.name !== 'RenderingCancelledException' && token === this._renderToken) {
                this.loadError.set('Không đọc được file PDF này.');
            }
        } finally {
            if (token === this._renderToken) {
                this.loading.set(false);
            }
        }
    }
}
