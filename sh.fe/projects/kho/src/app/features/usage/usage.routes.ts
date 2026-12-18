import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PublishPageComponent } from './publish/publish-page.component';

const PUBLISH_PERMISSIONS = [PermissionConstants.MENU_PUBLISH, PermissionConstants.FUNCTION_PUBLISH_VIEW];

export const USAGE_ROUTES: Routes = [{ path: 'publish', component: PublishPageComponent, canActivate: [permissionGuard], data: { permissions: PUBLISH_PERMISSIONS } }];
