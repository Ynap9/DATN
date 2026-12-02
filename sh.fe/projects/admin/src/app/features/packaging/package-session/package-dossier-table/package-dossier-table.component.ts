import { Component, computed, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { finalize } from 'rxjs';
import { IPackageDocument, IPackageDossier } from '@/models/package-session.model';
import { PackageSessionService } from '@/services/package-session.service';
import { BaseComponent } from '@/shared/base/base.component';
import { StatusBadge } from '@/shared/components/status-badge/status-badge.component';
import { PACKAGE_DOCUMENT_PAGE_SIZE, PACKAGE_SESSION_STATUS, PACKAGE_SESSION_STATUS_VIEWS } from '@/shared/constants/package-session.constants';
import { SharedImports } from '@/shared/import.shared';

interface IDossierDocuments {
    loading: boolean;
    pageNumber: number;
    totalItems: number;
    items: IPackageDocument[];
}

// Bảng gói: lọc nhanh ở FE (gói đã về hết), bấm dòng mở danh sách file của gói, phân trang ngay trong dòng
@Component({
    selector: 'app-package-dossier-table',
    imports: [SharedImports, PaginatorModule, StatusBadge],
    templateUrl: './package-dossier-table.component.html',
})
export class PackageDossierTableComponent extends BaseComponent {
    private readonly _packageSessionService = inject(PackageSessionService);
    private readonly _destroyRef = inject(DestroyRef);

    sessionId = input.required<number>();
    dossiers = input.required<IPackageDossier[]>();

    readonly pageSize = PACKAGE_DOCUMENT_PAGE_SIZE;
    readonly filters = [
        { value: '', label: 'Tất cả' },
        { value: PACKAGE_SESSION_STATUS.FAILED, label: 'Lỗi' },
        { value: PACKAGE_SESSION_STATUS.WARNING, label: 'Cảnh báo' },
    ];
    readonly statusFilter = signal('');
    readonly filteredDossiers = computed(() => {
        const status = this.statusFilter();
        return status ? this.dossiers().filter((dossier) => dossier.status === status) : this.dossiers();
    });
    // Mở dòng nào thì giữ trang file của dòng đó; tải lại kết quả thì đóng hết
    documentsByDossier = new Map<number, IDossierDocuments>();

    constructor() {
        super();
        effect(() => {
            this.dossiers();
            this.documentsByDossier = new Map();
        });
    }

    countByStatus(status: string) {
        return status ? this.dossiers().filter((dossier) => dossier.status === status).length : this.dossiers().length;
    }

    statusBadge(status: string) {
        return PACKAGE_SESSION_STATUS_VIEWS[status] ?? { label: status, tone: 'gray' as const };
    }

    toggle(dossier: IPackageDossier) {
        if (this.documentsByDossier.delete(dossier.id)) return;
        this.loadDocuments(dossier.id, this.START_PAGE_NUMBER);
    }

    onPageChange(dossierId: number, event: PaginatorState) {
        this.loadDocuments(dossierId, (event.page ?? 0) + 1);
    }

    private loadDocuments(dossierId: number, pageNumber: number) {
        const current = this.documentsByDossier.get(dossierId);
        const state: IDossierDocuments = { loading: true, pageNumber, totalItems: current?.totalItems ?? 0, items: current?.items ?? [] };
        this.documentsByDossier.set(dossierId, state);
        this._packageSessionService
            .findDocumentPaging(this.sessionId(), { dossierId, pageNumber, pageSize: this.pageSize })
            .pipe(
                finalize(() => (state.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                state.items = res.data.items;
                state.totalItems = res.data.totalItems;
            });
    }
}
