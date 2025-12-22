using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using MvcEnglishListening.Models;

namespace MvcEnglishListening.Data
{
    public class MvcEnglishListeningContext : IdentityDbContext<User, UserRole, int>
    {
        public MvcEnglishListeningContext(DbContextOptions<MvcEnglishListeningContext> options)
            : base(options)
        {
        }

        public DbSet<AudioLesson> AudioLessons { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<StudentResult> StudentResults { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Настройка отношений
            modelBuilder.Entity<Question>()
                .HasOne(q => q.AudioLesson)
                .WithMany(al => al.Questions)
                .HasForeignKey(q => q.AudioLessonId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<StudentResult>()
                .HasOne(sr => sr.AudioLesson)
                .WithMany(al => al.StudentResults)
                .HasForeignKey(sr => sr.AudioLessonId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<StudentResult>()
                .HasOne(sr => sr.User)
                .WithMany(u => u.Results)
                .HasForeignKey(sr => sr.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Настройка JSON полей
            modelBuilder.Entity<AudioLesson>()
                .Property(al => al.VocabularyJson)
                .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<Question>()
                .Property(q => q.OptionsJson)
                .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<StudentResult>()
                .Property(sr => sr.AnswersJson)
                .HasColumnType("nvarchar(max)");

            modelBuilder.Entity<StudentResult>()
                .Property(sr => sr.DifficultQuestionsJson)
                .HasColumnType("nvarchar(max)");

            // Индексы
            modelBuilder.Entity<StudentResult>()
                .HasIndex(sr => new { sr.StudentId, sr.AudioLessonId });

            modelBuilder.Entity<AudioLesson>()
                .HasIndex(al => al.Level);

            modelBuilder.Entity<AudioLesson>()
                .HasIndex(al => al.Category);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.StudentId)
                .IsUnique()
                .HasFilter("[StudentId] IS NOT NULL");
        }
    }
}