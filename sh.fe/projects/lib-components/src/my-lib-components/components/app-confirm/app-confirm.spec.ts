import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppConfirmComponent } from './app-confirm';

describe('AppConfirmComponent', () => {
  let component: AppConfirmComponent;
  let fixture: ComponentFixture<AppConfirmComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppConfirmComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppConfirmComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
