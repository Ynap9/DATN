import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AccessLogListComponent } from './access-log/access-log-list.component';
import { PublishPageComponent } from './publish/publish-page.component';
import { SearchDetailComponent } from './search/search-detail/search-detail.component';
import { SearchPageComponent } from './search/search-page.component';

const PUBLISH_PERMISSIONS = [PermissionConstants.MENU_PUBLISH, PermissionConstants.FUNCTION_PUBLISH_VIEW];
const SEARCH_PERMISSIONS = [PermissionConstants.MENU_SEARCH, PermissionConstants.FUNCTION_SEARCH];

export const USAGE_ROUTES: Routes = [
    { path: 'search', component: SearchPageComponent, canActivate: [permissionGuard], data: { permissions: SEARCH_PERMISSIONS } },
    { path: 'search/:dossierId', component: SearchDetailComponent, canActivate: [permissionGuard], data: { permissions: SEARCH_PERMISSIONS } },
    { path: 'publish', component: PublishPageComponent, canActivate: [permissionGuard], data: { permissions: PUBLISH_PERMISSIONS } },
    { path: 'access-log', component: AccessLogListComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_ACCESS_LOG_VIEW] } },
];
