import { Component, computed, input } from '@angular/core';
import { IPackageExcelReport, IPackageSheetReport } from '@/models/package-session.model';
import { PACKAGE_MATCH_SCORE_WARNING } from '@/shared/constants/package-session.constants';
import { SharedImports } from '@/shared/import.shared';

type SheetView = IPackageSheetReport & { optionalMissing: string[] };
type ExcelView = IPackageExcelReport & { sheetViews: SheetView[]; hasError: boolean };

// Báo cáo ghép cột của từng Excel: mỗi sheet một thẻ, mặc định chỉ mở Excel có lỗi
@Component({
    selector: 'app-package-sheet-report',
    imports: [SharedImports],
    templateUrl: './package-sheet-report.component.html',
})
export class PackageSheetReportComponent {
    excels = input.required<IPackageExcelReport[]>();

    readonly scoreWarning = PACKAGE_MATCH_SCORE_WARNING;

    readonly views = computed<ExcelView[]>(() =>
        this.excels().map((excel) => {
            const sheetViews = excel.sheets.map((sheet) => ({ ...sheet, optionalMissing: sheet.missing.filter((name) => !sheet.missingRequired.includes(name)) }));
            return { ...excel, sheetViews, hasError: excel.errors.length > 0 || sheetViews.some((sheet) => sheet.missingRequired.length > 0) };
        }),
    );

    toScore(score: number) {
        return Math.round(score * 100);
    }
}
