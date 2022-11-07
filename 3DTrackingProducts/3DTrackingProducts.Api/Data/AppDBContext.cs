using System;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Models.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Api.Data
{
    public class AppDBContext : IdentityDbContext<User, Role, Guid>
    {
        public DbSet<Tag> Tags { get; set; }
        public DbSet<Log> Logs { get; set; }

        public AppDBContext(DbContextOptions<AppDBContext> options)
            : base(options)
        { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Tag>().HasMany<Log>(t => t.Logs).WithOne(l => l.Tag).HasForeignKey(l => l.TagId);
            base.OnModelCreating(builder);
        }
    }
}

