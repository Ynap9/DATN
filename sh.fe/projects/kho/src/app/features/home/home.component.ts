import { Component } from '@angular/core';
import { PageHeader } from '@app/ui';

@Component({
    selector: 'app-home',
    imports: [PageHeader],
    template: `<app-page-header title="Trang chủ" [breadcrumbs]="[]" />`,
})
export class HomeComponent {}
