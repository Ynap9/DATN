import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppPasswordComponent } from './app-password';

describe('AppPasswordComponent', () => {
  let component: AppPasswordComponent;
  let fixture: ComponentFixture<AppPasswordComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppPasswordComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppPasswordComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
