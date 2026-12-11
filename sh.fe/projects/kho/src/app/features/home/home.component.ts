import { Component } from '@angular/core';
import { PageHeader } from '@/shared/components/page-header/page-header.component';

@Component({
    selector: 'app-home',
    imports: [PageHeader],
    template: `<app-page-header title="Trang chủ" [breadcrumbs]="[]" />`,
})
export class HomeComponent {}
