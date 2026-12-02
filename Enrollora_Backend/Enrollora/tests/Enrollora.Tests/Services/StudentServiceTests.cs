using Enrollora.Api.DTOs;
using Enrollora.Api.Data;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Tests.Services;

public class StudentServiceTests
{
    private static async Task<(SqliteConnection, ApplicationDbContext, StudentService)>
        CreateServiceAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);

        await context.Database.EnsureCreatedAsync();

// Ignore SQLite check constraints for this service test.
await context.Database.ExecuteSqlRawAsync(
    "PRAGMA ignore_check_constraints = ON;");

var repository = new Repository<Student>(context);        var service = new StudentService(repository);

        return (connection, context, service);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsStudent_WhenStudentExists()
    {
        var (connection, context, service) = await CreateServiceAsync();

        try
        {
            var student = new Student
            {
                Name = "Sowndarya",
                Email = "sowndarya@test.com",
                Department = "Computer Science",
                Age = 21,
                CGPA = 8.45m,
                Status = StudentStatus.Pending
            };

            context.Students.Add(student);
            await context.SaveChangesAsync();

            var result = await service.GetByIdAsync(
                student.StudentId, CancellationToken.None);

            Assert.Equal("Sowndarya", result.Name);
            Assert.Equal("sowndarya@test.com", result.Email);
            Assert.Equal(StudentStatus.Pending, result.Status);
        }
        finally
        {
            await context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsException_WhenStudentDoesNotExist()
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
public async Task UpdateAsync_UpdatesStudent_WhenStudentExists()
{
    var (connection, context, service) = await CreateServiceAsync();

    try
    {
        var student = new Student
        {
            Name = "Sowndarya",
            Email = "sowndarya@test.com",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.45m,
            Status = StudentStatus.Pending
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

        var request = new UpdateStudentRequest
        {
            Name = "Sowndarya Updated",
            Department = "Information Technology",
            Age = 22,
            CGPA = 9.00m
        };

        var result = await service.UpdateAsync(
            student.StudentId, request, CancellationToken.None);

        Assert.Equal("Sowndarya Updated", result.Name);
        Assert.Equal("Information Technology", result.Department);
        Assert.Equal(22, result.Age);
        Assert.Equal(9.00m, result.CGPA);
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
[Fact]
public async Task GetMeAsync_ReturnsStudent_WhenStudentExists()
{
    var (connection, context, service) = await CreateServiceAsync();

    try
    {
        var student = new Student
        {
            Name = "Sowndarya",
            Email = "sowndarya@test.com",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.45m,
            Status = StudentStatus.Approved
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

        var result = await service.GetMeAsync(
            student.StudentId, CancellationToken.None);

        Assert.Equal(student.StudentId, result.StudentId);
        Assert.Equal("Sowndarya", result.Name);
        Assert.Equal("sowndarya@test.com", result.Email);
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
[Fact]
public async Task UpdateMeAsync_UpdatesStudent_WhenStudentExists()
{
    var (connection, context, service) = await CreateServiceAsync();

    try
    {
        var student = new Student
        {
            Name = "Sowndarya",
            Email = "sowndarya@test.com",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.45m,
            Status = StudentStatus.Approved
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

        var request = new UpdateStudentRequest
        {
            Name = "Sowndarya Updated",
            Department = "Information Technology",
            Age = 22,
            CGPA = 9.20m
        };

        var result = await service.UpdateMeAsync(
            student.StudentId, request, CancellationToken.None);

        Assert.Equal("Sowndarya Updated", result.Name);
        Assert.Equal("Information Technology", result.Department);
        Assert.Equal(22, result.Age);
        Assert.Equal(9.20m, result.CGPA);
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
[Fact]
public async Task ReviewAsync_ApprovesStudent_WhenStudentIsPending()
{
    var (connection, context, service) = await CreateServiceAsync();

    try
    {
        var student = new Student
        {
            Name = "Sowndarya",
            Email = "sowndarya@test.com",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.45m,
            Status = StudentStatus.Pending
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

       await service.ReviewAsync(
    student.StudentId,
    StudentStatus.Approved,
    CancellationToken.None);

var updatedStudent = await context.Students.FindAsync(student.StudentId);

Assert.Equal(StudentStatus.Approved, updatedStudent!.Status);
Assert.NotNull(updatedStudent.ReviewedAt);
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
[Fact]
public async Task ReviewAsync_RejectsStudent_WhenStudentIsPending()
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
            CGPA = 7.80m,
            Status = StudentStatus.Pending
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

        await service.ReviewAsync(
            student.StudentId,
            StudentStatus.Rejected,
            CancellationToken.None);

        var updatedStudent = await context.Students.FindAsync(student.StudentId);

        Assert.Equal(StudentStatus.Rejected, updatedStudent!.Status);
        Assert.NotNull(updatedStudent.ReviewedAt);
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
[Fact]
public async Task ReviewAsync_ThrowsException_WhenStatusIsInvalid()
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
            CGPA = 7.80m,
            Status = StudentStatus.Pending
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ReviewAsync(
                student.StudentId,
                StudentStatus.Pending,
                CancellationToken.None));
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
[Fact]
public async Task DeleteAsync_DeletesStudent_WhenStudentExists()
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
            CGPA = 7.80m,
            Status = StudentStatus.Pending
        };

        context.Students.Add(student);
        await context.SaveChangesAsync();

        await service.DeleteAsync(
            student.StudentId, CancellationToken.None);

        var deletedStudent = await context.Students
            .FindAsync(student.StudentId);

        Assert.Null(deletedStudent);
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}

[Fact]
public async Task DeleteAsync_ThrowsException_WhenStudentHasEnrollments()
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
            CGPA = 7.80m,
            Status = StudentStatus.Approved
        };

        var course = new Course
        {
            CourseName = "C# Programming",
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 30
        };

        context.Students.Add(student);
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var enrollment = new Enrollment
        {
            StudentId = student.StudentId,
            CourseId = course.CourseId,
            Status = EnrollmentStatus.Active
        };

        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeleteAsync(
                student.StudentId, CancellationToken.None));
    }
    finally
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
}
