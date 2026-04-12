using LMS.Application.Interfaces;
using LMS.Domain.Exceptions;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LMS.Infrastructure.Services;

public class TranscriptPdfService(ApplicationDbContext context) : ITranscriptPdfService
{
    static TranscriptPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GenerateTranscriptAsync(Guid studentId)
    {
        var student = await context.Students.AsNoTracking()
            .FirstOrDefaultAsync(dbStudent => dbStudent.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (!student.GraduatedAt.HasValue)
            throw new TranscriptNotAvailableException();

        var rows = await context.ExamSubmissions
            .AsNoTracking()
            .Include(examSubmission => examSubmission.Exam)
            .Where(examSubmission => examSubmission.StudentId == studentId)
            .OrderBy(examSubmission => examSubmission.Exam!.Title)
            .Select(examSubmission => new TranscriptRow(examSubmission.Exam!.Title, examSubmission.SubmittedAt, examSubmission.Grade, examSubmission.GradedAt))
            .ToListAsync();

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Header().Text("Exam grades transcript").FontSize(20).SemiBold();
                page.Content().Column(column =>
                {
                    column.Spacing(8);
                    column.Item().Text($"{student.Name} {student.Surname}").FontSize(14).SemiBold();
                    column.Item().Text($"Email: {student.Email}").FontSize(11);
                    if (student.GraduatedAt is { } graduated)
                        column.Item().Text($"Graduation recorded (UTC): {graduated:u}").FontSize(10).FontColor(Colors.Grey.Medium);
                    column.Item().Height(12);

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2.2f);
                            columns.RelativeColumn(2f);
                            columns.RelativeColumn(0.9f);
                            columns.RelativeColumn(2f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCell).Text("Exam");
                            header.Cell().Element(HeaderCell).Text("Submitted (UTC)");
                            header.Cell().Element(HeaderCell).Text("Grade");
                            header.Cell().Element(HeaderCell).Text("Graded (UTC)");
                        });

                        foreach (var row in rows)
                        {
                            table.Cell().Element(BodyCell).Text(row.Title);
                            table.Cell().Element(BodyCell).Text(row.SubmittedAt.ToString("u"));
                            table.Cell().Element(BodyCell).Text(row.Grade?.ToString() ?? "—");
                            table.Cell().Element(BodyCell).Text(row.GradedAt?.ToString("u") ?? "—");
                        }
                    });
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(textStyle => textStyle.FontSize(9).FontColor(Colors.Grey.Medium));
                    text.Span("Generated ");
                    text.Span(DateTime.UtcNow.ToString("u"));
                });
            });
        });

        return document.GeneratePdf();
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.DefaultTextStyle(textStyle => textStyle.SemiBold()).PaddingVertical(6).BorderBottom(1).BorderColor(Colors.Black);

    private static IContainer BodyCell(IContainer container) =>
        container.PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);

    private sealed record TranscriptRow(string Title, DateTime SubmittedAt, int? Grade, DateTime? GradedAt);
}
