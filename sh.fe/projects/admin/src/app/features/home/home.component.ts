import { Component, inject } from '@angular/core';
import { SharedService } from '@/services/shared.service';
import { AuthConstants } from '@/shared/constants/auth.constants';
import { HomeAdminComponent } from './home-admin/home-admin.component';

// Admin / SuperAdmin xem trang chủ Admin; vai khác giữ lời chào
@Component({
    selector: 'app-home',
    imports: [HomeAdminComponent],
    template: `
        @if (isAdmin) {
            <app-home-admin />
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

    readonly isAdmin = this._sharedService.isSuperAdmin() || this._sharedService.roles.includes(AuthConstants.ADMIN_ROLE);
}
