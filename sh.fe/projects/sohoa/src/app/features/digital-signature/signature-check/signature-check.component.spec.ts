import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { DialogService } from 'primeng/dynamicdialog';
import { of } from 'rxjs';
import { APP_HOME_URL } from '@app/ui';
import { IDiagnostic } from '@/models/signature-tool.model';
import { SignatureToolService } from '@/services/signature-tool.service';
import { SignatureCheckComponent } from './signature-check.component';

const DIAGNOSTIC: IDiagnostic = { items: [{ key: 'ocsp', name: 'OCSP', status: 1, message: 'Bình thường' }] };

describe('SignatureCheckComponent', () => {
    let fixture: ComponentFixture<SignatureCheckComponent>;
    let diagnose: jasmine.Spy;

    beforeEach(async () => {
        diagnose = jasmine.createSpy('diagnose').and.returnValue(of({ status: 1, data: DIAGNOSTIC }));
        await TestBed.configureTestingModule({
            imports: [SignatureCheckComponent],
            providers: [
                provideRouter([]),
                provideNoopAnimations(),
                providePrimeNG(),
                MessageService,
                ConfirmationService,
                DialogService,
                { provide: APP_HOME_URL, useValue: '/sohoa' },
                { provide: SignatureToolService, useValue: { diagnose } },
            ],
        }).compileComponents();

        fixture = TestBed.createComponent(SignatureCheckComponent);
        fixture.detectChanges();
    });

    it('mở popup lần đầu thì chạy chẩn đoán, mở lại không chạy nữa', () => {
        const component = fixture.componentInstance;

        component.openDiagnostic();
        expect(component.showDiagnostic).toBeTrue();
        expect(component.diagnostic).toEqual(DIAGNOSTIC);

        component.showDiagnostic = false;
        component.openDiagnostic();
        expect(diagnose).toHaveBeenCalledTimes(1);
    });

    it('Chạy lại gọi chẩn đoán thêm một lần', () => {
        const component = fixture.componentInstance;

        component.openDiagnostic();
        component.diagnose();

        expect(diagnose).toHaveBeenCalledTimes(2);
    });
});
