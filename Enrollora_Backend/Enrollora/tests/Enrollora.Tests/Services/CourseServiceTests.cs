
using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Tests.Services;

public class CourseServiceTests
{
    private static async Task<(SqliteConnection, ApplicationDbContext, CourseService)>
        CreateServiceAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);

        await context.Database.EnsureCreatedAsync();

        await context.Database.ExecuteSqlRawAsync(
            "PRAGMA ignore_check_constraints = ON;");

        var courseRepository = new Repository<Course>(context);
        var enrollmentRepository = new Repository<Enrollment>(context);

        var service = new CourseService(
            courseRepository,
            enrollmentRepository);

        return (connection, context, service);
    }

    private static Course CreateCourse(
        string name = "C# Programming",
        decimal fees = 5000,
        int capacity = 30,
        bool isActive = true)
    {
        return new Course
        {
            CourseName = name,
            Duration = "3 Months",
            Fees = fees,
            Capacity = capacity,
            IsActive = isActive
        };
    }

    [Fact]
    public async Task GetCoursesAsync_ReturnsCoursesWithEnrollmentCounts()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = new Student
            {
                Name = "Alice",
                Email = "alice@test.com",
                Department = "Computer Science",
                Age = 21,
                CGPA = 8.5m,
                Status = StudentStatus.Approved
            };

            var course = CreateCourse(capacity: 30);

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            context.Enrollments.Add(new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = course.CourseId,
                Status = EnrollmentStatus.Active
            });

            await context.SaveChangesAsync();

            var result = await service.GetCoursesAsync(
                new CourseQuery(),
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(1, result.Items[0].EnrolledCount);
            Assert.Equal(29, result.Items[0].AvailableSeats);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetCoursesAsync_FiltersCoursesBySearchAndStatus()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            context.Courses.AddRange(
                CreateCourse("C# Programming", isActive: true),
                CreateCourse("Java Programming", isActive: false),
                CreateCourse("Python Programming", isActive: true));

            await context.SaveChangesAsync();

            var result = await service.GetCoursesAsync(
                new CourseQuery
                {
                    Search = "Python",
                    IsActive = true
                },
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal("Python Programming", result.Items[0].CourseName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetCoursesAsync_ReturnsAvailableCourses()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = new Student
            {
                Name = "Alice",
                Email = "alice@test.com",
                Department = "Computer Science",
                Age = 21,
                CGPA = 8.5m,
                Status = StudentStatus.Approved
            };

            var availableCourse = CreateCourse("Available Course", capacity: 5);
            var fullCourse = CreateCourse("Full Course", capacity: 1);

            context.Students.Add(student);
            context.Courses.AddRange(availableCourse, fullCourse);
            await context.SaveChangesAsync();

            context.Enrollments.Add(new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = fullCourse.CourseId,
                Status = EnrollmentStatus.Active
            });

            await context.SaveChangesAsync();

            var result = await service.GetCoursesAsync(
                new CourseQuery { Availability = "available" },
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal("Available Course", result.Items[0].CourseName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetCoursesAsync_ReturnsFullCourses()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = new Student
            {
                Name = "Alice",
                Email = "alice@test.com",
                Department = "Computer Science",
                Age = 21,
                CGPA = 8.5m,
                Status = StudentStatus.Approved
            };

            var course = CreateCourse("Full Course", capacity: 1);

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            context.Enrollments.Add(new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = course.CourseId,
                Status = EnrollmentStatus.Active
            });

            await context.SaveChangesAsync();

            var result = await service.GetCoursesAsync(
                new CourseQuery { Availability = "full" },
                CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal("Full Course", result.Items[0].CourseName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetCoursesAsync_AppliesPaginationAndSorting()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            context.Courses.AddRange(
                CreateCourse("Java"),
                CreateCourse("Python"),
                CreateCourse("CSharp"));

            await context.SaveChangesAsync();

            var result = await service.GetCoursesAsync(
                new CourseQuery
                {
                    PageNumber = 1,
                    PageSize = 2,
                    SortBy = "name",
                    SortOrder = "asc"
                },
                CancellationToken.None);

            Assert.Equal(2, result.Items.Count);
            Assert.Equal(3, result.TotalRecords);
            Assert.Equal(2, result.TotalPages);
            Assert.Equal("CSharp", result.Items[0].CourseName);
            Assert.Equal("Java", result.Items[1].CourseName);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCourse_WhenCourseExists()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = new Student
            {
                Name = "Alice",
                Email = "alice@test.com",
                Department = "Computer Science",
                Age = 21,
                CGPA = 8.5m,
                Status = StudentStatus.Approved
            };

            var course = CreateCourse();

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            context.Enrollments.Add(new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = course.CourseId,
                Status = EnrollmentStatus.Active
            });

            await context.SaveChangesAsync();

            var result = await service.GetByIdAsync(
                course.CourseId,
                CancellationToken.None);

            Assert.Equal("C# Programming", result.CourseName);
            Assert.Equal(1, result.EnrolledCount);
            Assert.Equal(29, result.AvailableSeats);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsException_WhenCourseDoesNotExist()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.GetByIdAsync(999, CancellationToken.None));
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_CreatesCourseSuccessfully()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var request = new SaveCourseRequest
            {
                CourseName = "  Java Programming  ",
                Duration = "  4 Months  ",
                Fees = 6000,
                Capacity = 40,
                IsActive = true
            };

            var result = await service.CreateAsync(
                request, CancellationToken.None);

            Assert.Equal("Java Programming", result.CourseName);
            Assert.Equal("4 Months", result.Duration);
            Assert.Equal(6000, result.Fees);
            Assert.Equal(40, result.Capacity);
            Assert.Equal(0, result.EnrolledCount);

            Assert.Single(await context.Courses.ToListAsync());
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task UpdateAsync_UpdatesCourse_WhenCourseExists()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var course = CreateCourse();
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var request = new SaveCourseRequest
            {
                CourseName = "Updated C# Course",
                Duration = "6 Months",
                Fees = 8000,
                Capacity = 50,
                IsActive = true
            };

            var result = await service.UpdateAsync(
                course.CourseId,
                request,
                CancellationToken.None);

            Assert.Equal("Updated C# Course", result.CourseName);
            Assert.Equal("6 Months", result.Duration);
            Assert.Equal(8000, result.Fees);
            Assert.Equal(50, result.Capacity);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task UpdateAsync_ThrowsException_WhenCapacityIsBelowActiveEnrollments()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = new Student
            {
                Name = "Alice",
                Email = "alice@test.com",
                Department = "Computer Science",
                Age = 21,
                CGPA = 8.5m,
                Status = StudentStatus.Approved
            };

            var course = CreateCourse(capacity: 5);

            context.Students.Add(student);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            context.Enrollments.Add(new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = course.CourseId,
                Status = EnrollmentStatus.Active
            });

            await context.SaveChangesAsync();

            var request = new SaveCourseRequest
            {
                CourseName = "Updated Course",
                Duration = "3 Months",
                Fees = 5000,
                Capacity = 0,
                IsActive = true
            };

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateAsync(
                    course.CourseId,
                    request,
                    CancellationToken.None));
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task DeactivateAsync_DeactivatesCourse()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var course = CreateCourse(isActive: true);
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            await service.DeactivateAsync(
                course.CourseId,
                CancellationToken.None);

            var updatedCourse = await context.Courses
                .FindAsync(course.CourseId);

            Assert.NotNull(updatedCourse);
            Assert.False(updatedCourse.IsActive);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
