import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { ARCHIVE_DATA_LABEL } from '@/shared/constants/archive.constants';
import { SEARCH_TAB, SEARCH_TAB_PARAM } from '@/shared/constants/full-text-search.constants';
import { DocumentFullTextComponent } from './document-full-text/document-full-text.component';
import { DocumentListComponent } from './document-list.component';

// Tìm văn bản cho cán bộ: theo từng trường đặc tả hoặc trong nội dung văn bản
@Component({
    selector: 'app-document-search-page',
    imports: [SharedImports, PageHeader, TabsModule, DocumentListComponent, DocumentFullTextComponent],
    templateUrl: './document-search-page.component.html',
})
export class DocumentSearchPageComponent extends BaseComponent {
    private readonly _destroyRef = inject(DestroyRef);
    readonly breadcrumbs: MenuItem[] = [{ label: ARCHIVE_DATA_LABEL }, { label: 'Tìm văn bản' }];
    readonly tabs = SEARCH_TAB;
    activeTab: string = SEARCH_TAB.FIELD;

    override ngOnInit(): void {
        this._activatedRoute.queryParams.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            this.activeTab = params[SEARCH_TAB_PARAM] === SEARCH_TAB.CONTENT ? SEARCH_TAB.CONTENT : SEARCH_TAB.FIELD;
        });
    }

    onTabChange(value: string | number | undefined) {
        this.router.navigate([], { relativeTo: this._activatedRoute, queryParams: value === SEARCH_TAB.CONTENT ? { [SEARCH_TAB_PARAM]: value } : {} });
    }
}
