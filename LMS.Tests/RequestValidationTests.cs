using LMS.Application.Constants;
using LMS.Application.Models.Requests;
using LMS.Application.Validators.Faculty;
using LMS.Application.Validators.Group;
using LMS.Application.Validators.Homework;
using LMS.Application.Validators.News;
using LMS.Application.Validators.Payment;
using LMS.Application.Validators.Room;
using LMS.Application.Validators.Student;
using LMS.Domain.Enums;
using LMS.Domain.Models.Requests;

namespace LMS.Tests;

/// <summary>
/// Input that used to reach the database (and fail there with a 500) or slip through
/// unchecked must now be rejected by the request validators.
/// </summary>
public class RequestValidationTests
{
    private static string Text(int length) => new('a', length);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFaculty_RequiresAName(string? name) =>
        Assert.False(new CreateFacultyRequestValidator().Validate(new CreateFacultyRequest { Name = name }).IsValid);

    [Fact]
    public void CreateFaculty_RejectsNamesLongerThanTheColumn() =>
        Assert.False(new CreateFacultyRequestValidator().Validate(new CreateFacultyRequest { Name = Text(FieldLimits.CatalogName + 1) }).IsValid);

    [Theory]
    [InlineData(null, true)]
    [InlineData(4000.50, true)]
    [InlineData(0.0, false)]
    [InlineData(-1.0, false)]
    [InlineData(10.123, false)]
    [InlineData(1_000_001.0, false)]
    public void UpdateFaculty_BasePriceIsOptionalButMustBePositive(double? price, bool valid)
    {
        var request = new UpdateFacultyRequest { Name = "Design", BasePrice = (decimal?)price };
        Assert.Equal(valid, new UpdateFacultyRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void CreateRoom_RejectsNamesLongerThanTheColumn() =>
        Assert.False(new CreateRoomRequestValidator().Validate(new CreateRoomRequest { Name = Text(FieldLimits.RoomName + 1) }).IsValid);

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void GroupSettings_CapacityStaysWithinTheLimit(int max, bool valid) =>
        Assert.Equal(valid, new UpdateGroupSettingsRequestValidator().Validate(new UpdateGroupSettingsRequest { MaxStudent = max }).IsValid);

    [Fact]
    public void CreateNews_RejectsDescriptionsLongerThanTheColumn()
    {
        var request = new CreateNewsRequest { Title = "News", Description = Text(FieldLimits.NewsDescription + 1), Banner = "https://example.com/a.png", Type = default(NewsTypes) };
        Assert.False(new CreateNewsRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void TeacherReview_StarsMustBeOneToFive(int stars)
    {
        var request = new SubmitTeacherReviewRequest { LessonId = Guid.NewGuid(), TeacherId = Guid.NewGuid(), Stars = stars };
        Assert.False(new SubmitTeacherReviewRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void StudentComment_RejectsEmptyAndOverlongContent()
    {
        var validator = new CreateStudentCommentRequestValidator();
        Assert.False(validator.Validate(new CreateStudentCommentRequest { Content = " " }).IsValid);
        Assert.False(validator.Validate(new CreateStudentCommentRequest { Content = Text(FieldLimits.StudentComment + 1) }).IsValid);
    }

    [Fact]
    public void AcademicLeave_EndMustFollowStart()
    {
        var request = new GrantAcademicLeaveRequest { StartDate = new DateOnly(2026, 3, 1), EndDate = new DateOnly(2026, 2, 1) };
        Assert.False(new GrantAcademicLeaveRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void MarkPaid_RejectsAnOverlongNote() =>
        Assert.False(new MarkInstallmentPaidRequestValidator().Validate(new MarkInstallmentPaidRequest { Note = new string('x', 501) }).IsValid);

    [Fact]
    public void MarkPaid_AcceptsAnEmptyRequest() =>
        Assert.True(new MarkInstallmentPaidRequestValidator().Validate(new MarkInstallmentPaidRequest()).IsValid);

    [Fact]
    public void CreateHomework_WithoutADeadline_FailsValidationInsteadOfThrowing()
    {
        var request = new CreateHomeworkRequest { Title = "Essay", GroupId = Guid.NewGuid(), File = Stream.Null, FileName = "a.pdf" };
        var result = new CreateHomeworkRequestValidator().Validate(request);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateHomeworkRequest.Deadline));
    }

    [Fact]
    public void GradeNote_IsLimitedToTheColumnLength()
    {
        var request = new GradeSubmissionRequest { Point = 10, Note = Text(FieldLimits.TeacherNote + 1) };
        Assert.False(new GradeSubmissionRequestValidator().Validate(request).IsValid);
    }
}
