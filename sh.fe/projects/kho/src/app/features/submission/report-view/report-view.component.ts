import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { PageHeader } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { ProcessDossierComponent } from '../process-dossier/process-dossier.component';

// Link trong mail / chuông báo cáo thu nộp: cơ quan quản lý nhà nước chỉ xem và tải hồ sơ quá trình, BE chặn đăng ký kho chưa gửi báo cáo
@Component({
    selector: 'app-report-view',
    imports: [PageHeader, ProcessDossierComponent],
    template: `
        <app-page-header title="Hồ sơ quá trình thu nộp" [breadcrumbs]="breadcrumbs" />
        <app-process-dossier [registrationId]="registrationId" />
    `,
})
export class ReportViewComponent {
    readonly breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Báo cáo thu nộp' }];
    readonly registrationId = Number(inject(ActivatedRoute).snapshot.paramMap.get('registrationId'));
}
