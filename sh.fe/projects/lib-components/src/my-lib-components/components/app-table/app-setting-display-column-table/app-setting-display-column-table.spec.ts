import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppSettingDisplayColumnTableComponent } from './app-setting-display-column-table';

describe('AppSettingDisplayColumnTableComponent', () => {
  let component: AppSettingDisplayColumnTableComponent;
  let fixture: ComponentFixture<AppSettingDisplayColumnTableComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppSettingDisplayColumnTableComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppSettingDisplayColumnTableComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
