import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppCalendarComponent } from './app-calendar';

describe('AppCalendarComponent', () => {
  let component: AppCalendarComponent;
  let fixture: ComponentFixture<AppCalendarComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppCalendarComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppCalendarComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
