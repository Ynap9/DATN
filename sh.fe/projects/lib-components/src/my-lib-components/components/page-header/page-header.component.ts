import { Component, inject, InjectionToken, input } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { Breadcrumb } from '../breadcrumb/breadcrumb.component';

export const APP_HOME_URL = new InjectionToken<string>('APP_HOME_URL');

@Component({
    selector: 'app-page-header',
    imports: [Breadcrumb],
    templateUrl: './page-header.component.html',
    styleUrl: './page-header.component.scss',
})
export class PageHeader {
    title = input.required<string>();
    breadcrumbs = input.required<MenuItem[]>();
    description = input<string>();

    readonly home: MenuItem = { icon: 'pi pi-home', routerLink: inject(APP_HOME_URL) };
}
