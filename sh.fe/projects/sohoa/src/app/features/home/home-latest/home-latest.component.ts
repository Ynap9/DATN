import { Component, computed, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { withLocationPrefix } from '@/shared/utils/location-label';

// Dải "Văn bản lưu / chấm gần nhất" + nút mở lại đúng văn bản đó
@Component({
    selector: 'app-home-latest',
    imports: [ButtonModule],
    templateUrl: './home-latest.component.html',
    styleUrl: './home-latest.component.scss',
})
export class HomeLatestComponent {
    private readonly _router = inject(Router);

    label = input.required<string>();
    time = input.required<string>();
    fileName = input.required<string>();
    box = input.required<string>();
    profileRange = input.required<string>();
    buttonLabel = input.required<string>();
    link = input.required<(string | number)[]>();

    boxLabel = computed(() => withLocationPrefix('Hộp', this.box(), ['hộp']) || 'Hộp —');

    // routerLink trên p-button làm cả thẻ host nhận focus và hiện viền ngoài nút
    open() {
        this._router.navigate(this.link());
    }
}
