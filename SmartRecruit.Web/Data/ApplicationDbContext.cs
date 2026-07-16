using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data.Entities;

namespace SmartRecruit.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<JobDescription> JobDescriptions { get; set; }
    public DbSet<Candidate> Candidates { get; set; }
    public DbSet<InterviewQuestion> InterviewQuestions { get; set; }
    public DbSet<InterviewSession> InterviewSessions { get; set; }
    public DbSet<InterviewAnswer> InterviewAnswers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // BẮT BUỘC giữ dòng này — nếu thiếu, các bảng AspNetUsers/AspNetRoles... sẽ không được tạo

        // Khi xoá JobDescription, không tự động xoá Candidate liên quan 
        modelBuilder.Entity<Candidate>()
            .HasOne(c => c.JobDescription)
            .WithMany(j => j.Candidates)
            .HasForeignKey(c => c.JobDescriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Khi xoá Candidate, tự động xoá luôn các câu hỏi phỏng vấn liên quan
        modelBuilder.Entity<InterviewQuestion>()
            .HasOne(q => q.Candidate)
            .WithMany(c => c.InterviewQuestions)
            .HasForeignKey(q => q.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);

        // Khi xoá Candidate, xoá luôn các buổi phỏng vấn (InterviewSession) liên quan
        modelBuilder.Entity<InterviewSession>()
            .HasOne(s => s.Candidate)
            .WithMany()
            .HasForeignKey(s => s.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);

        // Nếu tài khoản người phụ trách bị xoá, không xoá lịch sử phỏng vấn — chỉ gỡ liên kết
        modelBuilder.Entity<InterviewSession>()
            .HasOne(s => s.InterviewerUser)
            .WithMany()
            .HasForeignKey(s => s.InterviewerUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Xoá InterviewSession -> xoá luôn các câu trả lời ghi nhận trong buổi đó
        modelBuilder.Entity<InterviewAnswer>()
            .HasOne(a => a.InterviewSession)
            .WithMany(s => s.Answers)
            .HasForeignKey(a => a.InterviewSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Chặn xoá InterviewQuestion nếu đã có InterviewAnswer ghi nhận kết quả thực tế
        modelBuilder.Entity<InterviewAnswer>()
            .HasOne(a => a.InterviewQuestion)
            .WithMany()
            .HasForeignKey(a => a.InterviewQuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}