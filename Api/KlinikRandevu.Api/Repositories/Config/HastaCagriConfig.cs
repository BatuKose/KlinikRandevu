using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Repositories.Config
{
    internal class HastaCagriConfig : IEntityTypeConfiguration<HastaCagri>
    {
        public void Configure(EntityTypeBuilder<HastaCagri> builder)
        {
            builder.ToTable("HastaCagrilari");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.MuayeneId).IsRequired();
            builder.Property(x => x.PolNo).IsRequired();
            builder.Property(x => x.DoktorNo).IsRequired();
            builder.Property(x => x.KatNo).IsRequired(false);
            builder.Property(x => x.SiraNo).IsRequired();
            builder.Property(x => x.CagriNo).IsRequired();
            builder.Property(x => x.CagrilmaZamani).IsRequired();
            builder.Property(x => x.CagiranUserId).IsRequired(false);
            builder.Property(x => x.Gelmedi).IsRequired().HasDefaultValue(false);
            builder.Property(x => x.GelmediZamani).IsRequired(false);
            builder.HasIndex(x => x.MuayeneId);
            builder.HasIndex(x => x.CagrilmaZamani);
        }
    }
}
