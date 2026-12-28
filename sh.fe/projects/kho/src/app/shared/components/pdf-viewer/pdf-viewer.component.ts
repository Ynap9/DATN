import { Component, effect, ElementRef, input, OnDestroy, signal, untracked, viewChild, viewChildren } from '@angular/core';
import { SharedImports } from '@app/ui';
import { GlobalWorkerOptions, getDocument, PDFDocumentLoadingTask, PDFDocumentProxy, RenderTask } from 'pdfjs-dist';

GlobalWorkerOptions.workerSrc = '/shared/assets/pdf.worker.min.js';

const ZOOM_STEP = 0.25;
const ZOOM_MIN = 0.5;
const ZOOM_MAX = 3;
// Lề trong khung cuộn hai bên trang (px)
const PAGE_GUTTER = 32;

interface IPageView {
    number: number;
    width: number;
    height: number;
}

// Xem PDF bằng pdf.js: vẽ từng trang ra canvas, phóng / thu, cuộn; nhận URL hoặc ArrayBuffer, không dùng iframe
@Component({
    selector: 'app-pdf-viewer',
    imports: [SharedImports],
    templateUrl: './pdf-viewer.component.html',
})
export class PdfViewerComponent implements OnDestroy {
    readonly src = input<string | ArrayBuffer | null>(null);
    // Trang cuộn tới khi mở tài liệu; trống là trang đầu
    readonly startPage = input<number | null>(null);

    private readonly _scroller = viewChild<ElementRef<HTMLDivElement>>('scroller');
    private readonly _canvases = viewChildren<ElementRef<HTMLCanvasElement>>('pageCanvas');
    private _loadingTask?: PDFDocumentLoadingTask;
    private _document?: PDFDocumentProxy;
    private _renderTask?: RenderTask;
    // Lần vẽ mới làm lần vẽ cũ dừng giữa chừng
    private _renderToken = 0;

    readonly loading = signal(false);
    readonly error = signal<string | null>(null);
    readonly pages = signal<IPageView[]>([]);
    readonly zoom = signal(1);

    constructor() {
        effect(() => {
            const src = this.src();
            this.zoom.set(1);
            this.open(src);
        });
    }

    ngOnDestroy(): void {
        this._renderToken++;
        this._renderTask?.cancel();
        this._loadingTask?.destroy();
    }

    zoomIn() {
        this.setZoom(this.zoom() + ZOOM_STEP);
    }

    zoomOut() {
        this.setZoom(this.zoom() - ZOOM_STEP);
    }

    retry() {
        this.open(this.src());
    }

    get canZoomIn() {
        return this.zoom() < ZOOM_MAX;
    }

    get canZoomOut() {
        return this.zoom() > ZOOM_MIN;
    }

    private setZoom(value: number) {
        const zoom = Math.min(ZOOM_MAX, Math.max(ZOOM_MIN, value));
        if (zoom === this.zoom() || !this._document) return;
        this.zoom.set(zoom);
        this.render(this._document);
    }

    // Mở tài liệu mới; pdf.js giữ buffer bên worker nên đưa bản sao để nguồn gốc dùng lại được
    private async open(src: string | ArrayBuffer | null) {
        const token = ++this._renderToken;
        this._renderTask?.cancel();
        await this._loadingTask?.destroy();
        this._loadingTask = undefined;
        this._document = undefined;
        this.pages.set([]);
        this.error.set(null);
        if (!src) {
            this.loading.set(false);
            return;
        }
        this.loading.set(true);
        try {
            this._loadingTask = getDocument(typeof src === 'string' ? { url: src } : { data: new Uint8Array(src.slice(0)) });
            const document = await this._loadingTask.promise;
            if (token !== this._renderToken) return;
            this._document = document;
            await this.render(document, token, untracked(this.startPage));
        } catch (error) {
            if (token === this._renderToken && (error as { name?: string })?.name !== 'RenderingCancelledException') {
                this.error.set('Không mở được tệp PDF này.');
                this.loading.set(false);
            }
        }
    }

    // Vẽ lại mọi trang theo bề rộng khung × mức phóng; mở tới trang nào thì vẽ từ trang đó trước để không phải chờ
    private async render(document: PDFDocumentProxy, token = ++this._renderToken, startPage: number | null = null) {
        this._renderTask?.cancel();
        this.loading.set(true);
        try {
            const frameWidth = (this._scroller()?.nativeElement.clientWidth ?? 640) - PAGE_GUTTER;
            const views: IPageView[] = [];
            for (let number = 1; number <= document.numPages; number++) {
                const unscaled = (await document.getPage(number)).getViewport({ scale: 1 });
                const scale = (frameWidth * this.zoom()) / unscaled.width;
                views.push({ number, width: Math.floor(unscaled.width * scale), height: Math.floor(unscaled.height * scale) });
            }
            if (token !== this._renderToken) return;
            this.pages.set(views);
            this.loading.set(false);
            await new Promise((resolve) => setTimeout(resolve));
            const startIndex = startPage !== null && startPage <= views.length ? startPage - 1 : 0;
            if (startIndex > 0) this._canvases()[startIndex]?.nativeElement.scrollIntoView({ block: 'start' });
            for (const view of [...views.slice(startIndex), ...views.slice(0, startIndex)]) {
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
            if (token === this._renderToken && (error as { name?: string })?.name !== 'RenderingCancelledException') {
                this.error.set('Không vẽ được tệp PDF này.');
                this.loading.set(false);
            }
        }
    }
}
