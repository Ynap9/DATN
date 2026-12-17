import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AgencyDetailComponent } from './agency/agency-detail/agency-detail.component';
import { AgencyListComponent } from './agency/agency-list.component';

const AGENCY_PERMISSIONS = [PermissionConstants.MENU_AGENCY, PermissionConstants.FUNCTION_AGENCY_VIEW];

export const CATEGORY_ROUTES: Routes = [
    { path: 'agency', component: AgencyListComponent, canActivate: [permissionGuard], data: { permissions: AGENCY_PERMISSIONS } },
    { path: 'agency/:id', component: AgencyDetailComponent, canActivate: [permissionGuard], data: { permissions: AGENCY_PERMISSIONS } },
];
