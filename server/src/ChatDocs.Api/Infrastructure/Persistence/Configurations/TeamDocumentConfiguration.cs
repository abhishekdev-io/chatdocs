using ChatDocs.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatDocs.Api.Infrastructure.Persistence.Configurations;

public class TeamDocumentConfiguration
: IEntityTypeConfiguration<TeamDocument>
{
    public void Configure(EntityTypeBuilder<TeamDocument> builder)
    {
        builder.HasKey(td => new
        {
            td.TeamId,
            td.DocumentId
        });

        builder.Property(td => td.AssignedAt)
            .IsRequired();

        builder.HasOne(td => td.Team)
            .WithMany(t => t.TeamDocuments)
            .HasForeignKey(td => td.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(td => td.Document)
            .WithMany(d => d.TeamDocuments)
            .HasForeignKey(td => td.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
