import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { ITopicDetail } from '@/models/topic.model';
import { TopicService } from '@/services/topic.service';
import { NATIONALITY_SCOPES, ORGANIZATION_SCOPES, scopeToApi, scopeToControl } from '@/shared/constants/usage.constants';

// Trưng bày chuyên đề cho độc giả: công tắc Công khai + khoanh vùng hai trục; người duyệt công bố bật thẳng, không qua đề xuất.
// Độc giả chỉ thấy hồ sơ Đang lưu của chuyên đề đã công bố từ mục lục trở lên. Đóng trả true khi đã lưu
@Component({
    selector: 'app-topic-public-dialog',
    imports: [SharedImports, AppSelectComponent, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <p class="mt-0 mb-4 text-sm text-muted-color">
                {{ topic.publishedDossierCount }} / {{ topic.dossierCount }} hồ sơ đã công bố từ mục lục trở lên sẽ hiện cho độc giả khi chuyên đề công khai.
            </p>
            <label class="mb-4 flex items-center gap-2 text-sm font-semibold">
                <p-checkbox formControlName="isPublic" [binary]="true" (onChange)="syncScopes()" />Công khai trưng bày
            </label>
            <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <app-select label="Khoanh vùng: quốc tịch" formControlName="nationalityScope" [options]="nationalityScopes" optionLabel="label" optionValue="value"
                    [required]="true" />
                <app-select label="Khoanh vùng: cơ quan" formControlName="organizationScope" [options]="organizationScopes" optionLabel="label"
                    optionValue="value" [required]="true" />
            </div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-save" label="Lưu" [loading]="saving" />
            </div>
        </form>
    `,
})
export class TopicPublicDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _topicService = inject(TopicService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly topic: ITopicDetail = this._config.data.topic;
    readonly nationalityScopes = NATIONALITY_SCOPES;
    readonly organizationScopes = ORGANIZATION_SCOPES;

    saving = false;

    override form = new FormGroup({
        isPublic: new FormControl(this.topic.isPublic, { nonNullable: true }),
        nationalityScope: new FormControl(scopeToControl(this.topic.nationalityScope), { nonNullable: true }),
        organizationScope: new FormControl(scopeToControl(this.topic.organizationScope), { nonNullable: true }),
    });

    override ngOnInit(): void {
        this.syncScopes();
    }

    // Không công khai thì khoanh vùng không còn nghĩa nên khoá hai ô
    syncScopes() {
        const isPublic = this.form.controls.isPublic.value;
        for (const control of [this.form.controls.nationalityScope, this.form.controls.organizationScope]) {
            if (isPublic) control.enable();
            else control.disable();
        }
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        const value = this.form.getRawValue();
        this.saving = true;
        this._topicService
            .updatePublic(this.topic.id, {
                isPublic: value.isPublic,
                nationalityScope: value.isPublic ? scopeToApi(value.nationalityScope) : null,
                organizationScope: value.isPublic ? scopeToApi(value.organizationScope) : null,
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, value.isPublic ? 'Đã công khai trưng bày chuyên đề' : 'Đã thôi trưng bày chuyên đề')) this._ref.close(true);
            });
    }
}
