
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CourseListComponent } from './course-list';
import { CourseService } from '../course.service';

describe('CourseListComponent', () => {
  let component: CourseListComponent;
  let fixture: ComponentFixture<CourseListComponent>;

  const mockCourseService = {
    getCourses: () =>
      of({
        items: [],
        totalRecords: 0,
        totalPages: 0,
        pageNumber: 1,
        pageSize: 10,
      }),
    createCourse: () => of({}),
    updateCourse: () => of({}),
    deactivateCourse: () => of({ message: 'Success' }),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CourseListComponent],
      providers: [
        {
          provide: CourseService,
          useValue: mockCourseService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CourseListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the course list component', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with an empty course list', () => {
    expect(component.courses()).toEqual([]);
  });

  it('should load courses successfully', () => {
    expect(component.isLoading()).toBe(false);
    expect(component.totalRecords()).toBe(0);
  });

  it('should open the add course form', () => {
    component.openAddCourse();

    expect(component.showAddCourseForm()).toBe(true);
  });

  it('should close the add course form', () => {
    component.openAddCourse();
    component.closeAddCourse();

    expect(component.showAddCourseForm()).toBe(false);
  });
});
