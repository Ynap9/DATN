import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppInputNumberComponent } from './app-input-number';

describe('AppInputNumberComponent', () => {
  let component: AppInputNumberComponent;
  let fixture: ComponentFixture<AppInputNumberComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppInputNumberComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppInputNumberComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
