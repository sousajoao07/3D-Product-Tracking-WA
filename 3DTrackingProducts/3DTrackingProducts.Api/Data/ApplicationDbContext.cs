using System;
using System.Reflection.Emit;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Models.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Data
{
    public class ApplicationDbContext : IdentityDbContext<User, Role, Guid>
    {
        public virtual DbSet<Log> Logs { get; set; }
        public virtual DbSet<Tag> Tags { get; set; }
        public virtual DbSet<Room> Rooms { get; set; }
        public virtual DbSet<Category> Categories { get; set; }
        public virtual DbSet<TagPosition> TagPositions { get; set; }
        public virtual DbSet<PairAntenna> PairAntennas { get; set; }
        public virtual DbSet<Tag3DPosition> Tag3DPositions { get; set; }
        public virtual DbSet<ControlTag> ControlTags { get; set; }
        public virtual DbSet<RoomTag> RoomsTags { get; set; }
        public virtual DbSet<Rack> Racks { get; set; }
        public virtual DbSet<RackPosition> RackPositions { get; set; }
        public virtual DbSet<RackPositionTag> RackPositionsTags { get; set; }
        public virtual DbSet<RoomCalibration> RoomCalibrations { get; set; }
        public virtual DbSet<RoomCalibrationPoint> RoomCalibrationPoints { get; set; }

        public ApplicationDbContext()
        {

        }
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Tag>().HasMany(t => t.Logs).WithOne(l => l.Tag).HasForeignKey(l => l.TagEPC).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Category>().HasMany(c => c.Tags).WithOne(t => t.Category).HasForeignKey(t => t.CategoryId);

            builder.Entity<Tag>().HasMany(t => t.TagPositions).WithOne(tp => tp.Tag).HasForeignKey(t => t.TagEPC);

            builder.Entity<Room>().HasMany<PairAntenna>(r => r.antennas).WithOne(a => a.Room).HasForeignKey(a => a.idRoom).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<User>(b =>
            {
                b.Property(u => u.FirstName).IsRequired(false);
                b.Property(u => u.LastName).IsRequired(false);
            });


            builder.Entity<Tag3DPosition>().HasOne(m => m.ControlTagLeft)
               .WithMany(m => m.Tag3DPositionsLeft)
               .HasForeignKey(m => m.ControlTagEPCLeft)
               .IsRequired(true)
               .OnDelete(DeleteBehavior.NoAction);


            builder.Entity<Tag3DPosition>().HasOne(m => m.ControlTagRight)
               .WithMany(m => m.Tag3DPositionsRight)
               .HasForeignKey(m => m.ControlTagEPCRight)
               .IsRequired(true)
               .OnDelete(DeleteBehavior.NoAction);

            // Reading windows are queried by time, and the reader service streams logs in
            // continuously, so this table grows fast and needs the index to stay usable.
            builder.Entity<Log>().HasIndex(l => l.Timestamp);

            builder.Entity<RoomTag>().ToTable("RoomsTags").HasKey(rt => new { rt.RoomID, rt.TagID });

            builder.Entity<RoomTag>().HasOne(rt => rt.Room)
               .WithMany(r => r.RoomsTags)
               .HasForeignKey(rt => rt.RoomID)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RoomTag>().HasOne(rt => rt.Tag)
               .WithMany(t => t.RoomsTags)
               .HasForeignKey(rt => rt.TagID)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Rack>().HasOne(r => r.Room)
               .WithMany(rm => rm.Racks)
               .HasForeignKey(r => r.RoomId)
               .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<RackPosition>().HasOne(rp => rp.Rack)
               .WithMany(r => r.Positions)
               .HasForeignKey(rp => rp.RackId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RackPosition>().HasOne(rp => rp.ControlTag)
               .WithOne(ct => ct.RackPosition)
               .HasForeignKey<RackPosition>(rp => rp.EPC)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RackPosition>().HasIndex(rp => rp.EPC).IsUnique();

            builder.Entity<RackPositionTag>().HasOne(rpt => rpt.RackPosition)
               .WithMany(rp => rp.RackPositionsTags)
               .HasForeignKey(rpt => rpt.RackPositionId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RackPositionTag>().HasOne(rpt => rpt.Tag)
               .WithMany(t => t.RackPositionsTags)
               .HasForeignKey(rpt => rpt.TagEpc)
               .OnDelete(DeleteBehavior.Cascade);


            // Every calibration a room has had is kept; at most one of them is active at a time.
            builder.Entity<RoomCalibration>().HasIndex(c => c.RoomId)
               .IsUnique()
               .HasFilter("[DeactivatedAt] IS NULL");

            builder.Entity<RoomCalibration>().HasOne(c => c.Room)
               .WithMany()
               .HasForeignKey(c => c.RoomId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RoomCalibrationPoint>().HasOne(p => p.RoomCalibration)
               .WithMany(c => c.Points)
               .HasForeignKey(p => p.RoomCalibrationId)
               .OnDelete(DeleteBehavior.Cascade);


            builder.Entity<Role>().HasData(new Role
            {
                Id = Guid.Parse("15c86f2f-7c05-4590-b7bb-1337c0055db9"),
                Name = "Administrator",
                NormalizedName = "Administrator".ToUpper(),

            });

            builder.Entity<Role>().HasData(new Role
            {
                Id = Guid.Parse("d4e1506b-76f9-4774-b6d1-3a57ddb47f32"),
                Name = "Client",
                NormalizedName = "Client".ToUpper()
            });

            var adminUser = new User
            {
                Id = Guid.Parse("466e1dc3-3ca3-442f-a8b2-a477a935bc52"),
                UserName = "admin@email.pt",
                Email = "admin@email.pt",
                NormalizedEmail = "admin@email.pt".ToUpper()
            };
            var passwordHasher = new PasswordHasher<User>();
            adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, "Admin#.2022");

            builder.Entity<User>().HasData(adminUser);

            builder.Entity<IdentityUserRole<Guid>>().HasData(new IdentityUserRole<Guid>
            {
                RoleId = Guid.Parse("15c86f2f-7c05-4590-b7bb-1337c0055db9"),
                UserId = Guid.Parse("466e1dc3-3ca3-442f-a8b2-a477a935bc52")
            });
        }
    }
}

