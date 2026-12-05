import { Component, inject } from '@angular/core';
import { SharedService } from '@/services/shared.service';
import { ASSIGNMENT_ROLE } from '@/shared/constants/assignment.constants';
import { AuthConstants } from '@/shared/constants/auth.constants';
import { MEMBER_ROLE } from '@/shared/constants/project-member.constants';
import { HomeAdminComponent } from './home-admin/home-admin.component';
import { HomeDataComponent } from './home-data/home-data.component';
import { HomeLeaderComponent } from './home-leader/home-leader.component';
import { HomeQaComponent } from './home-qa/home-qa.component';

// Nhiều vai thì lấy một trang theo thứ tự Admin > Leader > Nhập liệu > QA; không vai nào giữ lời chào
@Component({
    selector: 'app-home',
    imports: [HomeAdminComponent, HomeLeaderComponent, HomeDataComponent, HomeQaComponent],
    template: `
        @if (isAdmin) {
            <app-home-admin />
        } @else if (roles.includes(leaderRole)) {
            <app-home-leader />
        } @else if (roles.includes(dataRole)) {
            <app-home-data />
        } @else if (roles.includes(qaRole)) {
            <app-home-qa />
        } @else {
            <div class="card">
                <h2 class="text-xl font-semibold mb-2">Xin chào</h2>
                <p class="text-muted-color">Chọn chức năng ở menu bên trái để bắt đầu.</p>
            </div>
        }
    `,
})
export class HomeComponent {
    private readonly _sharedService = inject(SharedService);

    readonly roles = this._sharedService.roles;
    readonly isAdmin = this._sharedService.isSuperAdmin() || this.roles.includes(AuthConstants.ADMIN_ROLE);
    readonly leaderRole = MEMBER_ROLE.LEADER;
    readonly dataRole = ASSIGNMENT_ROLE.DATA;
    readonly qaRole = ASSIGNMENT_ROLE.QA;
}
