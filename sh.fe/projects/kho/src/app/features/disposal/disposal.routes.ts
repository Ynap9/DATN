import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { DisposalListComponent } from './disposal-list/disposal-list.component';

const DISPOSAL_LIST_PERMISSIONS = [PermissionConstants.MENU_DISPOSAL_LIST, PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW];

export const DISPOSAL_ROUTES: Routes = [
    { path: 'list', component: DisposalListComponent, canActivate: [permissionGuard], data: { permissions: DISPOSAL_LIST_PERMISSIONS } },
];
