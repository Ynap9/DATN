import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AccessLogListComponent } from './access-log/access-log-list.component';

export const USAGE_ROUTES: Routes = [
    { path: 'access-log', component: AccessLogListComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_ACCESS_LOG_VIEW] } },
];
