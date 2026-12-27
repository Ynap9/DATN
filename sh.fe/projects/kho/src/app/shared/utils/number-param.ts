import { Params } from '@angular/router';

// Số nguyên dương trên URL; thiếu hoặc sai thì null
export function numberParam(params: Params, key: string): number | null {
    const value = Number(params[key]);
    return Number.isInteger(value) && value > 0 ? value : null;
}
