import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { ProjectAiConfigComponent } from './project-config/project-ai-config.component';
import { AiProviderDetailComponent } from './provider/ai-provider-detail.component';
import { AiProviderListComponent } from './provider/ai-provider-list.component';

// Tick một Function con không cấp key Menu cha nên nhận cả hai
const AI_PROVIDER_PERMISSIONS = [PermissionConstants.MENU_AI_PROVIDER, PermissionConstants.FUNCTION_AI_PROVIDER_VIEW];

export const AI_ROUTES: Routes = [
    { path: 'project-config', component: ProjectAiConfigComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_VIEW] } },
    { path: 'provider', component: AiProviderListComponent, canActivate: [permissionGuard], data: { permissions: AI_PROVIDER_PERMISSIONS } },
    { path: 'provider/:id', component: AiProviderDetailComponent, canActivate: [permissionGuard], data: { permissions: AI_PROVIDER_PERMISSIONS } },
];
