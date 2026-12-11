import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppInputTextComponent } from './app-input-text';

describe('AppInputTextComponent', () => {
  let component: AppInputTextComponent;
  let fixture: ComponentFixture<AppInputTextComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppInputTextComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppInputTextComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
