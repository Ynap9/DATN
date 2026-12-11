import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { AppNotFoundComponent } from '@app/ui';
import { authGuard } from '@/core/auth/guard/auth.guard';
import { AppLayout } from '@/core/layout/app-layout/app-layout';

export const routes: Routes = [
    { path: '', redirectTo: 'sohoa', pathMatch: 'full' },
    {
        path: 'auth',
        loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_PUBLIC_ROUTES),
    },
    {
        path: 'sohoa',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            { path: '', loadComponent: () => import('./features/home/home.component').then((m) => m.HomeComponent) },
            { path: 'auth', loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES) },
            { path: 'core', loadChildren: () => import('./features/core/core.routes').then((m) => m.CORE_ROUTES) },
            { path: 'construction', loadChildren: () => import('./features/construction/construction.routes').then((m) => m.CONSTRUCTION_ROUTES) },
            { path: 'digital-signature', loadChildren: () => import('./features/digital-signature/digital-signature.routes').then((m) => m.DIGITAL_SIGNATURE_ROUTES) },
            { path: 'packaging', loadChildren: () => import('./features/packaging/packaging.routes').then((m) => m.PACKAGING_ROUTES) },
            { path: 'operation', loadChildren: () => import('./features/operation/operation.routes').then((m) => m.OPERATION_ROUTES) },
            { path: 'ai', loadChildren: () => import('./features/ai/ai.routes').then((m) => m.AI_ROUTES) },
        ],
    },
    // Link cũ /admin (bookmark, redirect_uri, link đã gửi) giữ đường con và query khi sang /sohoa
    {
        path: 'admin',
        children: [
            {
                path: '**',
                redirectTo: ({ url, queryParams }) => inject(Router).createUrlTree(['/sohoa', ...url.map((segment) => segment.path)], { queryParams }),
            },
        ],
    },
    { path: '**', component: AppNotFoundComponent },
];
