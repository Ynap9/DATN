import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IViewAiModel } from '@/models/ai-model.model';
import { IViewAiProvider } from '@/models/ai-provider.model';
import { AI_CAPABILITY_OPTIONS, AI_PROTOCOL_OPTIONS, AI_PROVIDER_URL, AI_SCOPE_OPTIONS } from '@/shared/constants/ai-provider.constants';
import { ITableBadge } from '@/shared/models/data-table.models';

export function getProtocolLabel(protocol: string | null) {
    return AI_PROTOCOL_OPTIONS.find((option) => option.value === protocol)?.label ?? protocol ?? '—';
}

export function getScopeBadge(scope: string): ITableBadge {
    const option = AI_SCOPE_OPTIONS.find((item) => item.value === scope);
    return { label: option?.label ?? scope, tone: option?.tone ?? 'gray' };
}

export function getActiveBadge(isActive: boolean): ITableBadge {
    return isActive ? { label: 'Đang bật', tone: 'green' } : { label: 'Đã tắt', tone: 'gray' };
}

export function getCapabilityLabel(capability: string) {
    return capability.replace('_', ' ');
}

// Các ô dưới đây là CUSTOM_COMP của DataTable: luôn nhận đủ { row, rowIndex, data }
@Component({
    selector: 'app-ai-provider-name-cell',
    imports: [RouterLink],
    template: `
        <a class="flex min-w-[190px] flex-col no-underline" [routerLink]="[providerUrl, row().id]">
            <span class="whitespace-nowrap font-semibold text-[var(--app-ink)] hover:text-[var(--app-accent)]">{{ row().name }}</span>
            <span class="text-xs text-muted-color">{{ row().code }}</span>
        </a>
    `,
})
export class AiProviderNameCellComponent {
    row = input.required<IViewAiProvider>();
    rowIndex = input<number>();
    data = input<unknown>();

    readonly providerUrl = AI_PROVIDER_URL;
}

@Component({
    selector: 'app-ai-provider-key-cell',
    template: `
        @if (row().hasApiKey) {
            <span class="inline-flex items-center gap-1.5 font-mono text-xs text-muted-color"><i class="pi pi-key text-xs"></i>{{ row().apiKeyFingerprint }}…</span>
        } @else {
            <span class="rounded-full bg-[var(--app-bg)] px-2.5 py-[3px] text-xs font-semibold text-muted-color">Chưa có key</span>
        }
    `,
})
export class AiProviderKeyCellComponent {
    row = input.required<IViewAiProvider>();
    rowIndex = input<number>();
    data = input<unknown>();
}

@Component({
    selector: 'app-ai-model-name-cell',
    template: `
        <span class="flex min-w-[180px] flex-col">
            <span class="whitespace-nowrap font-semibold">{{ row().displayName }}</span>
            <span class="text-xs text-muted-color">{{ row().code }}</span>
        </span>
    `,
})
export class AiModelNameCellComponent {
    row = input.required<IViewAiModel>();
    rowIndex = input<number>();
    data = input<unknown>();
}

@Component({
    selector: 'app-ai-model-capability-cell',
    template: `
        <span class="flex flex-wrap gap-1">
            @for (capability of row().capabilities; track capability) {
                <span class="rounded-full bg-[var(--app-blue-soft)] px-2.5 py-[3px] text-xs text-[var(--app-blue)]" [title]="titleOf(capability)">{{ labelOf(capability) }}</span>
            } @empty {
                <span class="text-muted-color">—</span>
            }
        </span>
    `,
})
export class AiModelCapabilityCellComponent {
    row = input.required<IViewAiModel>();
    rowIndex = input<number>();
    data = input<unknown>();

    labelOf(capability: string) {
        return getCapabilityLabel(capability);
    }

    titleOf(capability: string) {
        return AI_CAPABILITY_OPTIONS.find((option) => option.value === capability)?.label ?? capability;
    }
}
