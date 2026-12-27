import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { BackupIncidentDetailComponent } from './backup/backup-incident-detail/backup-incident-detail.component';
import { BackupPageComponent } from './backup/backup-page.component';
import { BackupRunDetailComponent } from './backup/backup-run-detail/backup-run-detail.component';
import { DocumentEditComponent } from './document/document-edit/document-edit.component';
import { DocumentSearchPageComponent } from './document/document-search-page.component';
import { DossierDetailComponent } from './dossier/dossier-detail/dossier-detail.component';
import { DossierDuplicateComponent } from './dossier/dossier-duplicate/dossier-duplicate.component';
import { DossierDocumentPageComponent } from './dossier/dossier-document-page/dossier-document-page.component';
import { DossierListComponent } from './dossier/dossier-list.component';
import { FondsDetailComponent } from './fonds/fonds-detail/fonds-detail.component';
import { FondsListComponent } from './fonds/fonds-list.component';
import { TopicPageComponent } from './topic/topic-page.component';
import { IntegrityPageComponent } from './integrity/integrity-page.component';
import { IntegrityRunDetailComponent } from './integrity/integrity-run-detail/integrity-run-detail.component';
import { SignatureCheckPageComponent } from './signature-check/signature-check-page.component';
import { StorageMediumPageComponent } from './storage-medium/storage-medium-page.component';

const FONDS_PERMISSIONS = [PermissionConstants.MENU_FONDS, PermissionConstants.FUNCTION_FONDS_VIEW];
// Lối vào Dữ liệu lưu trữ: người chỉ xem hồ sơ (không xem phông) vẫn đi theo cấp Phông → Hồ sơ → Văn bản
const ARCHIVE_DATA_PERMISSIONS = [...FONDS_PERMISSIONS, PermissionConstants.MENU_DOSSIER, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
const DOSSIER_PERMISSIONS = [PermissionConstants.MENU_DOSSIER, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
const DOCUMENT_PERMISSIONS = [PermissionConstants.MENU_DOCUMENT, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
// Màn sửa văn bản mở từ màn văn bản của hồ sơ
const DOCUMENT_EDIT_PERMISSIONS = [PermissionConstants.MENU_DOSSIER, PermissionConstants.MENU_DOCUMENT, PermissionConstants.FUNCTION_ARCHIVE_VIEW];
const TOPIC_PERMISSIONS = [PermissionConstants.MENU_TOPIC, PermissionConstants.FUNCTION_TOPIC_VIEW];
const INTEGRITY_PERMISSIONS = [PermissionConstants.MENU_INTEGRITY, PermissionConstants.FUNCTION_INTEGRITY_VIEW];
const SIGNATURE_CHECK_PERMISSIONS = [PermissionConstants.MENU_SIGNATURE_CHECK, PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW];
const BACKUP_PERMISSIONS = [PermissionConstants.MENU_BACKUP, PermissionConstants.FUNCTION_BACKUP_VIEW];
const STORAGE_MEDIUM_PERMISSIONS = [PermissionConstants.MENU_STORAGE_MEDIUM, PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW];

export const ARCHIVE_ROUTES: Routes = [
    { path: 'fonds', component: FondsListComponent, canActivate: [permissionGuard], data: { permissions: ARCHIVE_DATA_PERMISSIONS } },
    { path: 'fonds/:id', component: FondsDetailComponent, canActivate: [permissionGuard], data: { permissions: FONDS_PERMISSIONS } },
    { path: 'fonds/:fondsId/dossier', component: DossierListComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'dossier', component: DossierListComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'dossier/:id', component: DossierDetailComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'dossier/:id/document', component: DossierDocumentPageComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'dossier/:id/duplicate', component: DossierDuplicateComponent, canActivate: [permissionGuard], data: { permissions: DOSSIER_PERMISSIONS } },
    { path: 'document', component: DocumentSearchPageComponent, canActivate: [permissionGuard], data: { permissions: DOCUMENT_PERMISSIONS } },
    { path: 'document/:id', component: DocumentEditComponent, canActivate: [permissionGuard], data: { permissions: DOCUMENT_EDIT_PERMISSIONS } },
    { path: 'topic', component: TopicPageComponent, canActivate: [permissionGuard], data: { permissions: TOPIC_PERMISSIONS } },
    { path: 'integrity', component: IntegrityPageComponent, canActivate: [permissionGuard], data: { permissions: INTEGRITY_PERMISSIONS } },
    { path: 'integrity/run/:id', component: IntegrityRunDetailComponent, canActivate: [permissionGuard], data: { permissions: INTEGRITY_PERMISSIONS } },
    { path: 'signature-check', component: SignatureCheckPageComponent, canActivate: [permissionGuard], data: { permissions: SIGNATURE_CHECK_PERMISSIONS } },
    { path: 'backup', component: BackupPageComponent, canActivate: [permissionGuard], data: { permissions: BACKUP_PERMISSIONS } },
    { path: 'backup/run/:id', component: BackupRunDetailComponent, canActivate: [permissionGuard], data: { permissions: BACKUP_PERMISSIONS } },
    { path: 'backup/incident/:id', component: BackupIncidentDetailComponent, canActivate: [permissionGuard], data: { permissions: BACKUP_PERMISSIONS } },
    { path: 'storage-medium', component: StorageMediumPageComponent, canActivate: [permissionGuard], data: { permissions: STORAGE_MEDIUM_PERMISSIONS } },
];
