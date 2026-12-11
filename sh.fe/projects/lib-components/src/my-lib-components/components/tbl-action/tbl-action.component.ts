import { Component, computed, input, output } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { MenuModule } from 'primeng/menu';
import { ITableAction } from '../../shared/models/data-table.models';

@Component({
    selector: 'app-tbl-action',
    imports: [ButtonModule, MenuModule],
    templateUrl: './tbl-action.component.html',
})
export class TblAction {
    actions = input.required<ITableAction[]>();
    row = input<unknown>();
    icon = input('pi pi-ellipsis-h');

    action = output<string>();

    readonly menuTokens = {
        list: { padding: '6px', gap: '4px' },
        item: { padding: '8px 12px', borderRadius: '6px', gap: '10px' },
    };

    // Không còn mục nào hiện thì template bỏ cả nút
    menuItems = computed<MenuItem[]>(() =>
        this.actions()
            .filter((item) => item.visible?.(this.row()) ?? true)
            .map((item) => {
                const reason = item.disabledReason?.(this.row()) ?? null;
                return {
                    label: item.label,
                    icon: item.icon,
                    disabled: reason !== null,
                    state: { danger: item.severity === 'danger', reason },
                    command: () => this.action.emit(item.type),
                };
            }),
    );
}
