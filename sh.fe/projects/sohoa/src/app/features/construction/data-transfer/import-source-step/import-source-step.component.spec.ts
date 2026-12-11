import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { DialogService } from 'primeng/dynamicdialog';
import { of } from 'rxjs';
import { ISheetHeader } from '@/models/document-field.model';
import { SubmissionService } from '@/services/submission.service';
import { IMPORT_SOURCE } from '@/shared/constants/submission.constants';
import { ImportSourceStepComponent } from './import-source-step.component';

const PROJECT_URL = 'https://docs.google.com/spreadsheets/d/abc';
const SHEETS: ISheetHeader[] = [
    { sheetName: 'Tổng hợp', headers: ['A'] },
    { sheetName: 'Dữ liệu', headers: ['A', 'B'] },
];

describe('ImportSourceStepComponent', () => {
    let fixture: ComponentFixture<ImportSourceStepComponent>;
    let getImportSheetHeaders: jasmine.Spy;
    let messageService: MessageService;

    beforeEach(async () => {
        getImportSheetHeaders = jasmine.createSpy('getImportSheetHeaders').and.returnValue(of({ status: 1, data: SHEETS }));
        await TestBed.configureTestingModule({
            imports: [ImportSourceStepComponent],
            providers: [
                provideRouter([]),
                provideHttpClient(),
                provideHttpClientTesting(),
                provideNoopAnimations(),
                providePrimeNG(),
                MessageService,
                ConfirmationService,
                DialogService,
                { provide: SubmissionService, useValue: { getImportSheetHeaders } },
            ],
        }).compileComponents();

        messageService = TestBed.inject(MessageService);
        spyOn(messageService, 'add');
        fixture = TestBed.createComponent(ImportSourceStepComponent);
        // Link + tên sheet của dự án điền sẵn như wizard làm khi mở bước 1
        fixture.componentRef.setInput('projectId', 1);
        fixture.componentRef.setInput('documentTypeId', 2);
        fixture.componentRef.setInput('source', IMPORT_SOURCE.SHEET);
        fixture.componentRef.setInput('url', PROJECT_URL);
        fixture.componentRef.setInput('urlGoogleSheetSync', PROJECT_URL);
        fixture.componentRef.setInput('googleSheetName', 'Dữ liệu');
        fixture.componentRef.setInput('startColumn', 1);
        fixture.detectChanges();
    });

    it('mở bước với link của dự án điền sẵn thì không tự đọc Google Sheet', () => {
        expect(getImportSheetHeaders).not.toHaveBeenCalled();
    });

    it('bấm Lấy danh sách sheet thì đọc và chọn sẵn sheet của dự án', () => {
        fixture.componentInstance.loadSheets();

        expect(getImportSheetHeaders).toHaveBeenCalledOnceWith({ projectId: 1, documentTypeId: 2, url: PROJECT_URL });
        expect(fixture.componentInstance.googleSheet()).toBe('Dữ liệu');
    });

    it('BE báo lỗi thì hiện toast, danh sách sheet rỗng, không có dòng chữ đỏ dưới ô', () => {
        getImportSheetHeaders.and.returnValue(of({ status: 0, message: 'Không đọc được link' }));

        fixture.componentInstance.loadSheets();
        fixture.detectChanges();

        expect(messageService.add).toHaveBeenCalledWith(jasmine.objectContaining({ severity: 'error', detail: 'Không đọc được link' }));
        expect(fixture.componentInstance.googleSheets()).toEqual([]);
        expect(fixture.nativeElement.querySelector('.text-\\[var\\(--app-red\\)\\]')).toBeNull();
    });
});
