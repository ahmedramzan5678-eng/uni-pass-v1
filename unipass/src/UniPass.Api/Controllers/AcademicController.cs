using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using UniPass.Api.Security;

namespace UniPass.Api.Controllers;

[ApiController, Route("api")]
public sealed class AcademicController(AcademicService academics) : ControllerBase
{
    [HttpGet("students/{id:long}"), Authorize(Policy = CampusRoles.Student)]
    public Task<ProfileResponse> Student(long id, CancellationToken ct) => academics.StudentAsync(User, id, ct);

    [HttpGet("students/{id:long}/enrollments"), Authorize(Policy = CampusRoles.Student)]
    public Task<List<OfferingResponse>> Enrollments(long id, CancellationToken ct) =>
        academics.CoursesAsync(User, id, AcademicScope.Student, ct);

    [HttpGet("students/{id:long}/timetable"), Authorize(Policy = CampusRoles.Student)]
    public Task<List<SessionResponse>> Timetable(long id, CancellationToken ct) => academics.TimetableAsync(User, id, ct);

    [HttpGet("teachers/{id:long}"), Authorize(Policy = CampusRoles.Teacher)]
    public Task<ProfileResponse> Teacher(long id, CancellationToken ct) => academics.TeacherAsync(User, id, ct);

    [HttpGet("teachers/{id:long}/assignments"), Authorize(Policy = CampusRoles.Teacher)]
    public Task<List<OfferingResponse>> Assignments(long id, CancellationToken ct) =>
        academics.CoursesAsync(User, id, AcademicScope.Teacher, ct);

    [HttpGet("teaching/offerings/{id:long}/sessions"), Authorize(Policy = CampusRoles.Teacher)]
    public Task<List<SessionResponse>> Classes(long id, CancellationToken ct) => academics.ClassesAsync(User, id, ct);

    [HttpGet("teaching/sessions/{id:long}"), Authorize(Policy = CampusRoles.Teacher)]
    public Task<SessionResponse> Session(long id, CancellationToken ct) => academics.SessionAsync(User, id, ct);
}
