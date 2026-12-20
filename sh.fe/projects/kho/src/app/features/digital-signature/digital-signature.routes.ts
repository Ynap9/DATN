import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SignatureCheckComponent } from './signature-check/signature-check.component';
import { SigningBatchListComponent } from './signing-batch-list/signing-batch-list.component';
import { SigningBatchComponent } from './signing-batch/signing-batch.component';
import { TemplateConfigComponent } from './template/template-config.component';
import { TemplateListComponent } from './template/template-list.component';

const TEMPLATE_PERMISSIONS = [PermissionConstants.MENU_TEMPLATE, PermissionConstants.FUNCTION_TEMPLATE_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN];
const SIGNING_BATCH_PERMISSIONS = [PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.FUNCTION_SIGNING_BATCH_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN];

export const DIGITAL_SIGNATURE_ROUTES: Routes = [
    { path: 'signing-batch', component: SigningBatchComponent, canActivate: [permissionGuard], data: { permissions: SIGNING_BATCH_PERMISSIONS } },
    { path: 'signing-batch-list', component: SigningBatchListComponent, canActivate: [permissionGuard], data: { permissions: SIGNING_BATCH_PERMISSIONS } },
    { path: 'signature-check', component: SignatureCheckComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY] } },
    { path: 'template', component: TemplateListComponent, canActivate: [permissionGuard], data: { permissions: TEMPLATE_PERMISSIONS } },
    { path: 'template/:id', component: TemplateConfigComponent, canActivate: [permissionGuard], data: { permissions: TEMPLATE_PERMISSIONS } },
];
