namespace LMS.Domain.Exceptions;

public class TranscriptNotAvailableException : Exception
{
    public TranscriptNotAvailableException() : base("Transcript is only available after the student has graduated.") { }
}
