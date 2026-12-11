import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { DialogService } from 'primeng/dynamicdialog';
import { AppTopbar } from './app-topbar';

describe('AppTopbar', () => {
    let fixture: ComponentFixture<AppTopbar>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [AppTopbar],
            providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), MessageService, DialogService],
        }).compileComponents();

        fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(fixture.componentInstance).toBeTruthy();
    });
});
