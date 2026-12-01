
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { StudentList } from './student-list';
import { StudentService } from '../student.service';

describe('StudentList', () => {
  let component: StudentList;
  let fixture: ComponentFixture<StudentList>;

  const mockStudentService = {
    getStudents: () =>
      of({
        items: [],
        totalRecords: 0,
        totalPages: 0,
        pageNumber: 1,
        pageSize: 5,
      }),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StudentList],
      providers: [
        {
          provide: StudentService,
          useValue: mockStudentService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(StudentList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load an empty student list', () => {
    expect(component.students).toEqual([]);
    expect(component.totalRecords).toBe(0);
    expect(component.isLoading).toBe(false);
    expect(component.errorMessage).toBe('');
  });

  it('should clear filters', () => {
    component.filters.search = 'Test';
    component.clearFilters();

    expect(component.filters.search).toBe('');
    expect(component.pageNumber).toBe(1);
  });
});
