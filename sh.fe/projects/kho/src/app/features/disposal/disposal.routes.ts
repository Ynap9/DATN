import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { unsavedChangesGuard } from '../category/form-template/unsaved-changes.guard';
import { DisposalListComponent } from './disposal-list/disposal-list.component';
import { ProposalDetailComponent } from './proposal-detail/proposal-detail.component';
import { ProposalListComponent } from './proposal-list/proposal-list.component';

const DISPOSAL_LIST_PERMISSIONS = [PermissionConstants.MENU_DISPOSAL_LIST, PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW];
const PROPOSAL_PERMISSIONS = [PermissionConstants.FUNCTION_DISPOSAL_VIEW];

export const DISPOSAL_ROUTES: Routes = [
    { path: 'list', component: DisposalListComponent, canActivate: [permissionGuard], data: { permissions: DISPOSAL_LIST_PERMISSIONS } },
    { path: 'proposal', component: ProposalListComponent, canActivate: [permissionGuard], data: { permissions: PROPOSAL_PERMISSIONS } },
    {
        path: 'proposal/:id',
        component: ProposalDetailComponent,
        canActivate: [permissionGuard],
        canDeactivate: [unsavedChangesGuard],
        data: { permissions: PROPOSAL_PERMISSIONS },
    },
];
