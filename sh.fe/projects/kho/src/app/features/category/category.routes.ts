import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AgencyDetailComponent } from './agency/agency-detail/agency-detail.component';
import { AgencyListComponent } from './agency/agency-list.component';
import { FormTemplateEditorComponent } from './form-template/form-template-editor/form-template-editor.component';
import { FormTemplateListComponent } from './form-template/form-template-list.component';
import { unsavedChangesGuard } from './form-template/unsaved-changes.guard';

const AGENCY_PERMISSIONS = [PermissionConstants.MENU_AGENCY, PermissionConstants.FUNCTION_AGENCY_VIEW];
const FORM_TEMPLATE_PERMISSIONS = [PermissionConstants.MENU_FORM_TEMPLATE, PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW];

export const CATEGORY_ROUTES: Routes = [
    { path: 'agency', component: AgencyListComponent, canActivate: [permissionGuard], data: { permissions: AGENCY_PERMISSIONS } },
    { path: 'agency/:id', component: AgencyDetailComponent, canActivate: [permissionGuard], data: { permissions: AGENCY_PERMISSIONS } },
    { path: 'form-template', component: FormTemplateListComponent, canActivate: [permissionGuard], data: { permissions: FORM_TEMPLATE_PERMISSIONS } },
    {
        path: 'form-template/:code',
        component: FormTemplateEditorComponent,
        canActivate: [permissionGuard],
        canDeactivate: [unsavedChangesGuard],
        data: { permissions: FORM_TEMPLATE_PERMISSIONS },
    },
];
