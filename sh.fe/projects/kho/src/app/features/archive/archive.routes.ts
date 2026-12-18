import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { DocumentEditComponent } from './document/document-edit/document-edit.component';
import { DocumentListComponent } from './document/document-list.component';
import { DossierDetailComponent } from './dossier/dossier-detail/dossier-detail.component';
import { DossierDuplicateComponent } from './dossier/dossier-duplicate/dossier-duplicate.component';
import { DossierListComponent } from './dossier/dossier-list.component';
import { TopicPageComponent } from './topic/topic-page.component';

const DOSSIER_PERMISSIONS = [PermissionConstants.MENU_DOSSIER, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
const DOCUMENT_PERMISSIONS = [PermissionConstants.MENU_DOCUMENT, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
// Màn sửa văn bản mở từ tab Tài liệu của hồ sơ
const DOCUMENT_EDIT_PERMISSIONS = [PermissionConstants.MENU_DOSSIER, PermissionConstants.MENU_DOCUMENT, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
const TOPIC_PERMISSIONS = [PermissionConstants.MENU_TOPIC, PermissionConstants.FUNCTION_TOPIC_VIEW];

export const ARCHIVE_ROUTES: Routes = [
    { path: 'dossier', component: DossierListComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'dossier/:id', component: DossierDetailComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'dossier/:id/duplicate', component: DossierDuplicateComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'document', component: DocumentListComponent, canActivate: [permissionGuard], data: { permissions: DOCUMENT_PERMISSIONS } },
    { path: 'document/:id', component: DocumentEditComponent, canActivate: [permissionGuard], data: { permissions: DOCUMENT_EDIT_PERMISSIONS } },
    { path: 'topic', component: TopicPageComponent, canActivate: [permissionGuard], data: { permissions: TOPIC_PERMISSIONS } },
];
