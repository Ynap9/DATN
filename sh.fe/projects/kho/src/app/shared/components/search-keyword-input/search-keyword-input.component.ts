import { Component, DestroyRef, ElementRef, inject, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { IBaseResponseWithData, SharedImports } from '@app/ui';
import { AutoComplete, AutoCompleteModule } from 'primeng/autocomplete';
import { catchError, EMPTY, Observable, Subscription } from 'rxjs';
import { SUGGEST_DELAY_MS, SUGGEST_MIN_LENGTH } from '@/shared/constants/full-text-search.constants';
import { SEARCH_KEYWORD_MAX_LENGTH } from '@/shared/constants/usage.constants';
import { splitMatch } from '@/shared/utils/split-match';

// Ô từ khoá có gợi ý, dùng chung cho màn Tra cứu và Tìm văn bản. Nút Tìm của form cha vẫn chạy như ô nhập thường
@Component({
    selector: 'app-search-keyword-input',
    imports: [SharedImports, AutoCompleteModule],
    templateUrl: './search-keyword-input.component.html',
})
export class SearchKeywordInputComponent {
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _element = inject<ElementRef<HTMLElement>>(ElementRef);
    private _loadSubscription?: Subscription;
    readonly maxLength = SEARCH_KEYWORD_MAX_LENGTH;
    readonly minLength = SUGGEST_MIN_LENGTH;
    readonly delay = SUGGEST_DELAY_MS;
    readonly split = splitMatch;

    readonly control = input.required<FormControl<string>>();
    readonly placeholder = input('');
    readonly suggest = input.required<(keyword: string) => Observable<IBaseResponseWithData<string[]>>>();
    // Chọn một gợi ý hoặc nhấn Enter khi khung gợi ý đang mở
    readonly searched = output<void>();

    suggestions: string[] = [];
    typed = '';
    panelStyle = { width: '' };
    private _submitted = '';

    load(query: string) {
        this._loadSubscription?.unsubscribe();
        // Đã bấm Tìm trong lúc chờ gõ xong: không mở gợi ý đè lên kết quả
        if (query === this._submitted) {
            this.suggestions = [];
            return;
        }
        this._submitted = '';
        // Gợi ý hỏng thì bỏ qua, người dùng vẫn gõ và tìm được
        this._loadSubscription = this.suggest()(query)
            .pipe(
                catchError(() => {
                    this.suggestions = [];
                    return EMPTY;
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.typed = query;
                // Khung gợi ý mặc định nở theo dòng dài nhất, phải ép bằng đúng ô tìm
                this.panelStyle = { width: `${this._element.nativeElement.offsetWidth}px` };
                this.suggestions = this._element.nativeElement.contains(document.activeElement) ? [...(res.data ?? [])] : [];
            });
    }

    onKeydown(event: Event, box: AutoComplete) {
        if ((event as KeyboardEvent).key !== 'Enter') return;
        const isChoosing = box.overlayVisible && box.focusedOptionIndex() !== -1;
        if (isChoosing) return;
        // Khung đang mở thì ô gợi ý chặn Enter gửi form nên phải tự báo tìm
        if (box.overlayVisible) this.submit();
        else this.stopSuggest();
    }

    submit() {
        this.stopSuggest();
        this.searched.emit();
    }

    private stopSuggest() {
        this._loadSubscription?.unsubscribe();
        this._submitted = this.control().value;
        this.suggestions = [];
    }
}
