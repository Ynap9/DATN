import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AccessLogListComponent } from './access-log/access-log-list.component';
import { LedgerPageComponent } from './ledger/ledger-page.component';
import { MyRequestDetailComponent } from './my-request/my-request-detail.component';
import { MyRequestFormComponent } from './my-request/my-request-form.component';
import { MyRequestListComponent } from './my-request/my-request-list.component';
import { PublishPageComponent } from './publish/publish-page.component';
import { ReaderDetailComponent } from './reader/reader-detail.component';
import { ReaderListComponent } from './reader/reader-list.component';
import { RequestDetailComponent } from './request/request-detail.component';
import { RequestListComponent } from './request/request-list.component';
import { SearchDetailComponent } from './search/search-detail/search-detail.component';
import { SearchKeywordListComponent } from './search-keyword/search-keyword-list.component';
import { SearchPageComponent } from './search/search-page.component';
import { TrackingListComponent } from './tracking/tracking-list.component';

const PUBLISH_PERMISSIONS = [PermissionConstants.MENU_PUBLISH, PermissionConstants.FUNCTION_PUBLISH_VIEW];
const SEARCH_PERMISSIONS = [PermissionConstants.MENU_SEARCH, PermissionConstants.FUNCTION_SEARCH];
const REQUEST_PERMISSIONS = [
    PermissionConstants.MENU_USAGE_REQUEST,
    PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW,
    PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE,
    PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE,
    PermissionConstants.FUNCTION_INFO_APPROVE,
];
const MY_REQUEST_PERMISSIONS = [PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE];
const TRACKING_PERMISSIONS = [PermissionConstants.MENU_TRACKING, PermissionConstants.FUNCTION_TRACKING_VIEW];
const LEDGER_PERMISSIONS = [PermissionConstants.MENU_LEDGER, PermissionConstants.FUNCTION_LEDGER_VIEW];
const READER_PERMISSIONS = [PermissionConstants.MENU_READER, PermissionConstants.FUNCTION_READER_VIEW, PermissionConstants.FUNCTION_READER_APPROVE];

export const USAGE_ROUTES: Routes = [
    { path: 'search', component: SearchPageComponent, canActivate: [permissionGuard], data: { permissions: SEARCH_PERMISSIONS } },
    { path: 'search/:dossierId', component: SearchDetailComponent, canActivate: [permissionGuard], data: { permissions: SEARCH_PERMISSIONS } },
    { path: 'publish', component: PublishPageComponent, canActivate: [permissionGuard], data: { permissions: PUBLISH_PERMISSIONS } },
    { path: 'reader', component: ReaderListComponent, canActivate: [permissionGuard], data: { permissions: READER_PERMISSIONS } },
    { path: 'reader/:id', component: ReaderDetailComponent, canActivate: [permissionGuard], data: { permissions: READER_PERMISSIONS } },
    { path: 'request', component: RequestListComponent, canActivate: [permissionGuard], data: { permissions: REQUEST_PERMISSIONS } },
    { path: 'request/:id', component: RequestDetailComponent, canActivate: [permissionGuard], data: { permissions: REQUEST_PERMISSIONS } },
    { path: 'my-request', component: MyRequestListComponent, canActivate: [permissionGuard], data: { permissions: MY_REQUEST_PERMISSIONS } },
    { path: 'my-request/new', component: MyRequestFormComponent, canActivate: [permissionGuard], data: { permissions: MY_REQUEST_PERMISSIONS } },
    { path: 'my-request/:id', component: MyRequestDetailComponent, canActivate: [permissionGuard], data: { permissions: MY_REQUEST_PERMISSIONS } },
    { path: 'tracking', component: TrackingListComponent, canActivate: [permissionGuard], data: { permissions: TRACKING_PERMISSIONS } },
    { path: 'ledger', component: LedgerPageComponent, canActivate: [permissionGuard], data: { permissions: LEDGER_PERMISSIONS } },
    { path: 'access-log', component: AccessLogListComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_ACCESS_LOG_VIEW] } },
    { path: 'search-keyword', component: SearchKeywordListComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_ACCESS_LOG_VIEW] } },
];
