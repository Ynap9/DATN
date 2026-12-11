import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppIconRequiredComponent } from './app-icon-required';

describe('AppIconRequiredComponent', () => {
  let component: AppIconRequiredComponent;
  let fixture: ComponentFixture<AppIconRequiredComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppIconRequiredComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppIconRequiredComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
