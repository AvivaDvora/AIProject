using FridayHelp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FridayHelp.Api.Repositories;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<HouseholdMember> HouseholdMembers => Set<HouseholdMember>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<MemberRole> MemberRoles => Set<MemberRole>();
    public DbSet<FridaySlot> FridaySlots => Set<FridaySlot>();
    public DbSet<Assignment> Assignments => Set<Assignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HouseholdMember>(e =>
        {
            e.ToTable("household_members");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            e.Property(x => x.BirthYear).HasColumnName("birth_year");
            e.Property(x => x.MemberType).HasColumnName("member_type").HasMaxLength(10).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.Password).HasColumnName("password").HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("roles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
            e.Property(x => x.MinAge).HasColumnName("min_age");
            e.Property(x => x.MaxAge).HasColumnName("max_age");
            e.Property(x => x.MinPeopleRequired).HasColumnName("min_people_required");
            e.Property(x => x.RequiresCertification).HasColumnName("requires_certification");
            e.Property(x => x.CertificationValidMonths).HasColumnName("certification_valid_months");
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<MemberRole>(e =>
        {
            e.ToTable("member_roles");
            e.HasKey(x => new { x.MemberId, x.RoleId });
            e.Property(x => x.MemberId).HasColumnName("member_id");
            e.Property(x => x.RoleId).HasColumnName("role_id");
            e.Property(x => x.CertifiedOn).HasColumnName("certified_on");
            e.Property(x => x.ExpiresOn).HasColumnName("expires_on");

            e.HasOne(x => x.Member).WithMany(m => m.MemberRoles)
                .HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Role).WithMany(r => r.MemberRoles)
                .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FridaySlot>(e =>
        {
            e.ToTable("friday_slots");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SlotDate).HasColumnName("slot_date");
            e.Property(x => x.StartTime).HasColumnName("start_time");
            e.Property(x => x.EndTime).HasColumnName("end_time");
            e.Property(x => x.RoleId).HasColumnName("role_id");

            e.HasOne(x => x.Role).WithMany(r => r.Slots)
                .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Assignment>(e =>
        {
            e.ToTable("assignments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SlotId).HasColumnName("slot_id");
            e.Property(x => x.MemberId).HasColumnName("member_id");
            e.Property(x => x.AssignedBy).HasColumnName("assigned_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => new { x.SlotId, x.MemberId }).IsUnique();

            e.HasOne(x => x.Slot).WithMany(s => s.Assignments)
                .HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Member).WithMany(m => m.Assignments)
                .HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedByMember).WithMany()
                .HasForeignKey(x => x.AssignedBy).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
