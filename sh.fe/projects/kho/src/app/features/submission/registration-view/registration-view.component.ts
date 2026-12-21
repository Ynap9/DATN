import { Component, Input } from '@angular/core';
import { SharedImports } from '@app/ui';
import { IReceiveSummary } from '@/models/submission-receive.model';
import { IRegistrationDetail } from '@/models/submission-registration.model';
import { CATALOG_ACCESS_MODES, CATALOG_SOURCES, CATALOG_TYPE } from '@/shared/constants/submission.constants';

// Phần chỉ xem của một đăng ký: thông tin (10 thông tin TT05 Đ23.1 + nội dung đăng ký), mục lục, lịch sử; dùng chung cho màn Tiếp nhận và Phê duyệt
@Component({
    selector: 'app-registration-view',
    imports: [SharedImports],
    templateUrl: './registration-view.component.html',
})
export class RegistrationViewComponent {
    @Input({ required: true }) section!: 'info' | 'catalog' | 'history';
    @Input({ required: true }) summary!: IReceiveSummary;
    @Input() detail: IRegistrationDetail | null = null;

    get isDossierCatalog() {
        return this.detail?.catalogType === CATALOG_TYPE.DOSSIER;
    }

    optionLabel(value: string | null | undefined) {
        const options = this.isDossierCatalog ? CATALOG_ACCESS_MODES : CATALOG_SOURCES;
        return options.find((option) => option.value === value)?.label ?? value ?? '';
    }
}
