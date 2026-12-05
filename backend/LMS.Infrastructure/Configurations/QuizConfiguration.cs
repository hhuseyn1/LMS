using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class QuizConfiguration : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> builder)
    {
        builder.ToTable("Quizzes");
        builder.HasKey(quiz => quiz.Id);
        builder.Property(quiz => quiz.Created).HasDefaultValueSql("now()");
        builder.Property(quiz => quiz.Title).IsRequired().HasMaxLength(200);
        builder.Property(quiz => quiz.Topic).IsRequired().HasMaxLength(200);

        builder.HasOne(quiz => quiz.Group)
               .WithMany()
               .HasForeignKey(quiz => quiz.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(quiz => quiz.Teacher)
               .WithMany()
               .HasForeignKey(quiz => quiz.TeacherId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(quiz => quiz.Questions)
               .WithOne(question => question.Quiz)
               .HasForeignKey(question => question.QuizId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(quiz => quiz.Sessions)
               .WithOne(session => session.Quiz)
               .HasForeignKey(session => session.QuizId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(quiz => quiz.GroupId);
    }
}

public class QuizQuestionConfiguration : IEntityTypeConfiguration<QuizQuestion>
{
    public void Configure(EntityTypeBuilder<QuizQuestion> builder)
    {
        builder.ToTable("QuizQuestions");
        builder.HasKey(question => question.Id);
        builder.Property(question => question.Text).IsRequired().HasMaxLength(1000);
        builder.Property(question => question.Options).IsRequired();
        builder.HasIndex(question => new { question.QuizId, question.Order });
    }
}

public class QuizSessionConfiguration : IEntityTypeConfiguration<QuizSession>
{
    public void Configure(EntityTypeBuilder<QuizSession> builder)
    {
        builder.ToTable("QuizSessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(session => session.StartedAt).HasDefaultValueSql("now()");

        builder.HasOne(session => session.Teacher)
               .WithMany()
               .HasForeignKey(session => session.TeacherId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(session => session.Participants)
               .WithOne(participant => participant.Session)
               .HasForeignKey(participant => participant.SessionId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(session => new { session.QuizId, session.Status });
    }
}

public class QuizParticipantConfiguration : IEntityTypeConfiguration<QuizParticipant>
{
    public void Configure(EntityTypeBuilder<QuizParticipant> builder)
    {
        builder.ToTable("QuizParticipants");
        builder.HasKey(participant => participant.Id);
        builder.Property(participant => participant.JoinedAt).HasDefaultValueSql("now()");

        builder.HasOne(participant => participant.Student)
               .WithMany()
               .HasForeignKey(participant => participant.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(participant => participant.Answers)
               .WithOne(answer => answer.Participant)
               .HasForeignKey(answer => answer.ParticipantId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(participant => new { participant.SessionId, participant.StudentId }).IsUnique();
    }
}

public class QuizAnswerConfiguration : IEntityTypeConfiguration<QuizAnswer>
{
    public void Configure(EntityTypeBuilder<QuizAnswer> builder)
    {
        builder.ToTable("QuizAnswers");
        builder.HasKey(answer => answer.Id);

        builder.HasOne(answer => answer.Question)
               .WithMany()
               .HasForeignKey(answer => answer.QuestionId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(answer => new { answer.ParticipantId, answer.QuestionId }).IsUnique();
    }
}
