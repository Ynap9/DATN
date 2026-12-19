import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REGISTRATION_NEW_PATH } from '@/shared/constants/submission.constants';
import { RegistrationDetailComponent } from './registration-detail/registration-detail.component';
import { RegistrationListComponent } from './registration-list/registration-list.component';

const VIEW = [PermissionConstants.FUNCTION_REGISTRATION_SUBMIT, PermissionConstants.FUNCTION_REGISTRATION_VIEW];

export const SUBMISSION_ROUTES: Routes = [
    { path: 'registration', component: RegistrationListComponent, canActivate: [permissionGuard], data: { permissions: VIEW } },
    {
        path: `registration/${REGISTRATION_NEW_PATH}`,
        component: RegistrationDetailComponent,
        canActivate: [permissionGuard],
        data: { permissions: [PermissionConstants.FUNCTION_REGISTRATION_SUBMIT] },
    },
    { path: 'registration/:id', component: RegistrationDetailComponent, canActivate: [permissionGuard], data: { permissions: VIEW } },
];
