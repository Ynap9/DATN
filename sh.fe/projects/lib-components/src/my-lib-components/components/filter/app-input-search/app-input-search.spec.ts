import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AppInputSearchComponent } from './app-input-search';

describe('AppInputSearchComponent', () => {
  let component: AppInputSearchComponent;
  let fixture: ComponentFixture<AppInputSearchComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppInputSearchComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AppInputSearchComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
