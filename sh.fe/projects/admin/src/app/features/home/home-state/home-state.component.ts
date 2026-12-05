import { Component, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';

// Trạng thái chung của trang chủ: không quyền, lỗi, có số (đang tải lại thì làm mờ), chưa có số thì skeleton
@Component({
    selector: 'app-home-state',
    imports: [ButtonModule, SkeletonModule],
    templateUrl: './home-state.component.html',
    styleUrl: './home-state.component.scss',
})
export class HomeStateComponent {
    canView = input.required<boolean>();
    loading = input.required<boolean>();
    error = input.required<boolean>();
    hasData = input.required<boolean>();
    retry = output<void>();
}
