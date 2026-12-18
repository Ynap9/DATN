import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize, forkJoin } from 'rxjs';
import { IFondsCheckStatus, IIntegrityCheckPlan } from '@/models/integrity-check.model';
import { IntegrityCheckService } from '@/services/integrity-check.service';
import { INTEGRITY_MAX_LENGTH } from '@/shared/constants/integrity-check.constants';

type FondsOption = IFondsCheckStatus & { label: string };

// Bắt đầu đợt kiểm: chọn kế hoạch năm, một phông trong kế hoạch và thiết bị / địa chỉ thiết bị lưu trữ (in vào biên bản)
@Component({
    selector: 'app-integrity-start-dialog',
    imports: [SharedImports, AppSelectComponent, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="flex flex-col gap-4">
                <app-select label="Kế hoạch năm" formControlName="planId" [options]="plans" optionLabel="label" optionValue="id" [required]="true"
                    placeholder="Chọn kế hoạch" (onChange)="onPlanChange()" />
                <app-select label="Phông" formControlName="fondsId" [options]="fondsOptions" optionLabel="label" optionValue="fondsId" [required]="true"
                    [filter]="true" placeholder="Chọn phông trong kế hoạch" />
                <app-input-text label="Thiết bị / địa chỉ thiết bị lưu trữ" formControlName="device" [required]="true" [maxlength]="'' + maxLength.DEVICE"
                    placeholder="Ví dụ: NAS-LT-01 · 10.20.0.15" />
                <p class="m-0 text-xs text-muted-color">Đợt kiểm chạy nền, tính lại SHA-256 toàn bộ tệp và kiểm dữ liệu chủ của mọi hồ sơ Đang lưu và Xem xét hủy.</p>
            </div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-play" label="Bắt đầu kiểm" [loading]="submitting" />
            </div>
        </form>
    `,
})
export class IntegrityStartDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _integrityCheckService = inject(IntegrityCheckService);
    private readonly _destroyRef = inject(DestroyRef);
    // Giữ nguyên khi bấm lại sau lỗi mạng để BE trả tác vụ cũ, không tạo đợt trùng
    private readonly _requestId = crypto.randomUUID();
    private _fonds: IFondsCheckStatus[] = [];
    private readonly _planFondsIds = new Map<number, number[]>();

    readonly maxLength = INTEGRITY_MAX_LENGTH;

    plans: (IIntegrityCheckPlan & { label: string })[] = [];
    fondsOptions: FondsOption[] = [];
    submitting = false;

    override form = new FormGroup({
        planId: new FormControl<number | null>(null, Validators.required),
        fondsId: new FormControl<number | null>(null, Validators.required),
        device: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    override ngOnInit(): void {
        forkJoin([this._integrityCheckService.findPlans(), this._integrityCheckService.findFondsStatus()])
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(([plansRes, fondsRes]) => {
                if (!this.isResponseSucceed(plansRes) || !this.isResponseSucceed(fondsRes)) return;
                this.plans = plansRes.data.map((plan) => ({ ...plan, label: `Năm ${plan.year} · ${plan.fondsCount} phông` }));
                this._fonds = fondsRes.data;
                const current = this.plans.find((plan) => plan.year === new Date().getFullYear()) ?? this.plans[0];
                if (current) {
                    this.form.controls.planId.setValue(current.id);
                    this.onPlanChange();
                }
            });
    }

    // Phông theo kế hoạch đang chọn; danh sách kế hoạch chỉ có số phông nên tải chi tiết theo năm
    onPlanChange() {
        const plan = this.plans.find((item) => item.id === this.form.controls.planId.value);
        this.form.controls.fondsId.setValue(null);
        this.fondsOptions = [];
        if (!plan) return;
        const cached = this._planFondsIds.get(plan.id);
        if (cached) {
            this.fondsOptions = this.toOptions(cached);
            return;
        }
        this._integrityCheckService
            .findPlanByYear(plan.year)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res) || !res.data) return;
                this._planFondsIds.set(plan.id, res.data.fondsIds);
                if (this.form.controls.planId.value === plan.id) this.fondsOptions = this.toOptions(res.data.fondsIds);
            });
    }

    close() {
        this._ref.close();
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        this.submitting = true;
        this._integrityCheckService
            .startRun({ planId: value.planId!, fondsId: value.fondsId!, device: value.device.trim(), requestId: this._requestId })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã bắt đầu đợt kiểm')) this._ref.close(res.data);
            });
    }

    private toOptions(fondsIds: number[]): FondsOption[] {
        return this._fonds.filter((fonds) => fondsIds.includes(fonds.fondsId)).map((fonds) => ({ ...fonds, label: `${fonds.fondsCode} · ${fonds.fondsName}` }));
    }
}
