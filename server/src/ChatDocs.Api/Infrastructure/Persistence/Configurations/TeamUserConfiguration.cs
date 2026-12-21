using ChatDocs.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatDocs.Api.Infrastructure.Persistence.Configurations;

public class TeamUserConfiguration
: IEntityTypeConfiguration<TeamUser>
{
    public void Configure(EntityTypeBuilder<TeamUser> builder)
    {
        builder.HasKey(ut => new
        {
            ut.UserId,
            ut.TeamId
        });

        builder.Property(ut => ut.JoinedAt)
            .IsRequired();

        builder.HasOne(ut => ut.AppUser)
            .WithMany(u => u.TeamUsers)
            .HasForeignKey(ut => ut.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ut => ut.Team)
            .WithMany(t => t.TeamUsers)
            .HasForeignKey(ut => ut.TeamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
