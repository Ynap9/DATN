import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REGISTRATION_NEW_PATH } from '@/shared/constants/submission.constants';
import { ApprovalDetailComponent } from './approval-detail/approval-detail.component';
import { ApprovalListComponent } from './approval-list/approval-list.component';
import { DueListComponent } from './due-list/due-list.component';
import { ReceiveDetailComponent } from './receive-detail/receive-detail.component';
import { ReceiveListComponent } from './receive-list/receive-list.component';
import { RegistrationDetailComponent } from './registration-detail/registration-detail.component';
import { RegistrationListComponent } from './registration-list/registration-list.component';
import { ReportViewComponent } from './report-view/report-view.component';

const VIEW = [PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW];
const RECEIVE = [PermissionConstants.FUNCTION_SUBMISSION_RECEIVE];
const APPROVE = [PermissionConstants.FUNCTION_SUBMISSION_APPROVE];
const REPORT_VIEW = [PermissionConstants.FUNCTION_SUBMISSION_REPORT_VIEW, ...RECEIVE, ...APPROVE];

export const SUBMISSION_ROUTES: Routes = [
    { path: 'registration', component: RegistrationListComponent, canActivate: [permissionGuard], data: { permissions: VIEW } },
    {
        path: `registration/${REGISTRATION_NEW_PATH}`,
        component: RegistrationDetailComponent,
        canActivate: [permissionGuard],
        data: { permissions: [PermissionConstants.FUNCTION_REGISTRATION_SUBMIT] },
    },
    { path: 'registration/:id', component: RegistrationDetailComponent, canActivate: [permissionGuard], data: { permissions: VIEW } },
    {
        path: 'due',
        component: DueListComponent,
        canActivate: [permissionGuard],
        data: { permissions: [PermissionConstants.MENU_SUBMISSION_DUE, PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW] },
    },
    { path: 'receive', component: ReceiveListComponent, canActivate: [permissionGuard], data: { permissions: RECEIVE } },
    { path: 'receive/:registrationId', component: ReceiveDetailComponent, canActivate: [permissionGuard], data: { permissions: RECEIVE } },
    { path: 'approval', component: ApprovalListComponent, canActivate: [permissionGuard], data: { permissions: APPROVE } },
    { path: 'approval/:registrationId', component: ApprovalDetailComponent, canActivate: [permissionGuard], data: { permissions: APPROVE } },
    { path: 'report/:registrationId', component: ReportViewComponent, canActivate: [permissionGuard], data: { permissions: REPORT_VIEW } },
];
