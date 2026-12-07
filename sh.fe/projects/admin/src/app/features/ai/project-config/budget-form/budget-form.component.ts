import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { finalize } from 'rxjs';
import { ProjectAiBudgetService } from '@/services/project-ai-budget.service';
import { BaseComponent } from '@/shared/base/base.component';
import { SharedImports } from '@/shared/import.shared';

export interface IBudgetFormDialogData {
    projectId: number;
    tokenLimit: number | null;
}

@Component({
    selector: 'app-budget-form',
    imports: [SharedImports, InputNumberModule],
    templateUrl: './budget-form.component.html',
})
export class BudgetFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IBudgetFormDialogData = inject(DynamicDialogConfig).data;
    private readonly _projectAiBudgetService = inject(ProjectAiBudgetService);
    private readonly _destroyRef = inject(DestroyRef);

    override form = new FormGroup({
        tokenLimit: new FormControl<number | null>(this._data.tokenLimit),
    });
    saving = false;

    // Đóng với true khi đã lưu
    onSubmit() {
        this.saving = true;
        this._projectAiBudgetService
            .save(this._data.projectId, { tokenLimit: this.form.controls.tokenLimit.value })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu hạn mức token')) this._ref.close(true);
            });
    }

    close() {
        this._ref.close();
    }
}
