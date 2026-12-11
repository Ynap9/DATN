import { Routes } from '@angular/router';
import { permissionGuard } from '@/core/auth/guard/permission.guard';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AuditLogListComponent } from './audit-log/audit-log-list.component';
import { BackgroundTaskListComponent } from './background-task/background-task-list.component';
import { NotificationListComponent } from './notification/notification-list.component';

export const CORE_ROUTES: Routes = [
    // Chỉ cần đăng nhập (authGuard ở layout), không key quyền, không có trên menu
    { path: 'notification', component: NotificationListComponent },
    { path: 'audit-log', component: AuditLogListComponent, canActivate: [permissionGuard], data: { permissions: [PermissionConstants.FUNCTION_AUDIT_LOG_VIEW] } },
    {
        path: 'background-task',
        component: BackgroundTaskListComponent,
        canActivate: [permissionGuard],
        data: { permissions: [PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW] },
    },
];
