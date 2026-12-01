
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { Dashboard } from './dashboard';
import { DashboardService } from './dashboard.service';

describe('Admin Dashboard', () => {
  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;

  const mockDashboardService = {
    getSummary: () => of({}),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        { provide: DashboardService, useValue: mockDashboardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the admin dashboard', () => {
    expect(component).toBeTruthy();
  });

  it('should load dashboard data successfully', () => {
    expect(component.isLoading).toBe(false);
    expect(component.errorMessage).toBe('');
    expect(component.summary).toEqual({});
  });
});
