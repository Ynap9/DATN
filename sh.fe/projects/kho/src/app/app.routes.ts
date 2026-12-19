import { Routes } from '@angular/router';
import { AppNotFoundComponent } from '@app/ui';
import { authGuard } from '@/core/auth/guard/auth.guard';
import { AppLayout } from '@/core/layout/app-layout/app-layout';

export const routes: Routes = [
    { path: '', redirectTo: 'kho', pathMatch: 'full' },
    {
        path: 'auth',
        loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_PUBLIC_ROUTES),
    },
    {
        path: 'kho',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            { path: '', loadComponent: () => import('./features/home/home.component').then((m) => m.HomeComponent) },
            { path: 'auth', loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES) },
            { path: 'core', loadChildren: () => import('./features/core/core.routes').then((m) => m.CORE_ROUTES) },
            { path: 'digital-signature', loadChildren: () => import('./features/digital-signature/digital-signature.routes').then((m) => m.DIGITAL_SIGNATURE_ROUTES) },
            { path: 'packaging', loadChildren: () => import('./features/packaging/packaging.routes').then((m) => m.PACKAGING_ROUTES) },
            { path: 'archive', loadChildren: () => import('./features/archive/archive.routes').then((m) => m.ARCHIVE_ROUTES) },
            { path: 'submission', loadChildren: () => import('./features/submission/submission.routes').then((m) => m.SUBMISSION_ROUTES) },
            { path: 'usage', loadChildren: () => import('./features/usage/usage.routes').then((m) => m.USAGE_ROUTES) },
            { path: 'disposal', loadChildren: () => import('./features/disposal/disposal.routes').then((m) => m.DISPOSAL_ROUTES) },
            { path: 'category', loadChildren: () => import('./features/category/category.routes').then((m) => m.CATEGORY_ROUTES) },
        ],
    },
    { path: '**', component: AppNotFoundComponent },
];
