import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { APP_MENU_ITEMS } from '@/app.menu';
import { APP_MENU } from '@/core/layout/model/layout.models';
import { LayoutService } from '@/core/layout/service/layout.service';
import { SharedService } from '@/services/shared.service';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { AppMenu } from './app-menu';

@Component({ template: '' })
class EmptyPage {}

describe('AppMenu', () => {
    let fixture: ComponentFixture<AppMenu>;
    let router: Router;
    let host: HTMLElement;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [AppMenu],
            providers: [
                provideRouter([{ path: '**', component: EmptyPage }]),
                { provide: APP_MENU, useValue: APP_MENU_ITEMS },
                { provide: SharedService, useValue: { isGranted: () => true } },
            ],
        }).compileComponents();

        fixture = TestBed.createComponent(AppMenu);
        router = TestBed.inject(Router);
        host = fixture.nativeElement;
        // Style thật của vùng cuộn nằm ở _menu.scss (không nạp trong test)
        Object.assign(host.style, { display: 'block', height: '120px', overflowY: 'auto' });
        document.body.appendChild(host);
        fixture.detectChanges();
    });

    afterEach(() => host.remove());

    // Chuyển màn rồi chờ setTimeout cuộn của menu chạy xong
    async function navigate(url: string) {
        await router.navigateByUrl(url);
        fixture.detectChanges();
        await new Promise((resolve) => setTimeout(resolve));
    }

    function activeLabels() {
        return [...host.querySelectorAll('a.active-route')].map((link) => link.textContent?.trim());
    }

    it('màn con vẫn sáng mục cha: Dự án, Mẫu chữ ký, Nhà cung cấp AI, Metadata', async () => {
        const cases: [string, string][] = [
            ['/sohoa/construction/project/5/metadata/3/check/9', 'Dự án'],
            ['/sohoa/digital-signature/template/7', 'Mẫu chữ ký'],
            ['/sohoa/ai/provider/2', 'Nhà cung cấp AI'],
            ['/sohoa/construction/metadata/4', 'Metadata'],
        ];
        for (const [url, label] of cases) {
            await navigate(url);
            expect(activeLabels()).withContext(url).toEqual([label]);
        }
    });

    it('đường dẫn chỉ trùng tiền tố chữ không làm sáng nhầm; Trang chủ chỉ sáng ở đúng /sohoa', async () => {
        await navigate('/sohoa/construction/project-config');
        expect(activeLabels()).toEqual(['Cấu hình']);

        await navigate('/sohoa');
        expect(activeLabels()).toEqual(['Trang chủ']);
    });

    it('vào màn có mục ở cuối menu thì vùng menu cuộn tới mục sáng', async () => {
        await navigate(BACKGROUND_TASK_URL);

        const hostRect = host.getBoundingClientRect();
        const linkRect = host.querySelector('a.active-route')!.getBoundingClientRect();
        expect(host.scrollTop).toBeGreaterThan(0);
        expect(linkRect.top).toBeGreaterThanOrEqual(hostRect.top);
        expect(linkRect.bottom).toBeLessThanOrEqual(hostRect.bottom + 1);
    });

    it('sidebar thu gọn trên desktop thì không cuộn', async () => {
        const layoutService = TestBed.inject(LayoutService);
        spyOn(layoutService, 'isDesktop').and.returnValue(true);
        layoutService.layoutState.update((state) => ({ ...state, staticMenuDesktopInactive: true }));

        await navigate(BACKGROUND_TASK_URL);

        expect(host.scrollTop).toBe(0);
    });
});
