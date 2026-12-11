import { withLocationPrefix } from '@/shared/utils/location-label';

// Dòng vị trí ở thanh trên màn Nhập liệu / QA: "Hồ sơ … · Hộp … · <metadata>", bỏ vế rỗng
export function buildLocationText(profileRange: string | null | undefined, box: string | null | undefined, documentTypeName: string) {
    return [withLocationPrefix('Hồ sơ', profileRange, ['hồ sơ', 'hs']), withLocationPrefix('Hộp', box, ['hộp']), documentTypeName].filter(Boolean).join(' · ');
}
