import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AgencyDetailComponent } from './agency/agency-detail/agency-detail.component';
import { AgencyListComponent } from './agency/agency-list.component';
import { BusinessRulePageComponent } from './business-rule/business-rule-page.component';
import { DocumentTypeDetailComponent } from './document-type/document-type-detail/document-type-detail.component';
import { DocumentTypeListComponent } from './document-type/document-type-list.component';
import { FormTemplateEditorComponent } from './form-template/form-template-editor/form-template-editor.component';
import { FormTemplateListComponent } from './form-template/form-template-list.component';
import { unsavedChangesGuard } from './form-template/unsaved-changes.guard';

const AGENCY_PERMISSIONS = [PermissionConstants.MENU_AGENCY, PermissionConstants.FUNCTION_AGENCY_VIEW];
const BUSINESS_RULE_PERMISSIONS = [PermissionConstants.MENU_RULE, PermissionConstants.FUNCTION_RULE_VIEW];
const DOCUMENT_TYPE_PERMISSIONS = [PermissionConstants.MENU_DOCUMENT_TYPE, PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW];
const FORM_TEMPLATE_PERMISSIONS = [PermissionConstants.MENU_FORM_TEMPLATE, PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW];

export const CATEGORY_ROUTES: Routes = [
    { path: 'agency', component: AgencyListComponent, canActivate: [permissionGuard], data: { permissions: AGENCY_PERMISSIONS } },
    { path: 'agency/:id', component: AgencyDetailComponent, canActivate: [permissionGuard], data: { permissions: AGENCY_PERMISSIONS } },
    { path: 'document-type', component: DocumentTypeListComponent, canActivate: [permissionGuard], data: { permissions: DOCUMENT_TYPE_PERMISSIONS } },
    {
        path: 'document-type/:id',
        component: DocumentTypeDetailComponent,
        canActivate: [permissionGuard],
        canDeactivate: [unsavedChangesGuard],
        data: { permissions: DOCUMENT_TYPE_PERMISSIONS },
    },
    { path: 'form-template', component: FormTemplateListComponent, canActivate: [permissionGuard], data: { permissions: FORM_TEMPLATE_PERMISSIONS } },
    {
        path: 'form-template/:code',
        component: FormTemplateEditorComponent,
        canActivate: [permissionGuard],
        canDeactivate: [unsavedChangesGuard],
        data: { permissions: FORM_TEMPLATE_PERMISSIONS },
    },
    { path: 'business-rule', component: BusinessRulePageComponent, canActivate: [permissionGuard], data: { permissions: BUSINESS_RULE_PERMISSIONS } },
];
