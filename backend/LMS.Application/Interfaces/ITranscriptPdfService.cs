namespace LMS.Application.Interfaces;

public interface ITranscriptPdfService
{
    Task<byte[]> GenerateTranscriptAsync(Guid studentId);
}
