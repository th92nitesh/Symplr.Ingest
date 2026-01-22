#nullable enable
using System.Collections.Generic;
using System.Reflection.Emit;
using Microsoft.EntityFrameworkCore;
using Symplr.PushContracts.Data.Entities;

namespace Symplr.PushContracts.Data
{
    public sealed class AppDbContext : DbContext
    {
        private readonly string _conn;
        public AppDbContext(string connectionString) => _conn = connectionString;

        public DbSet<FacilityContractEntity> FacilityContracts => Set<FacilityContractEntity>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlServer(_conn);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<FacilityContractEntity>();
            e.ToTable("SPAYER_CLNUP_INS_FACILITYCONTRACTS", "dbo");
            // If CONTRACTID is not unique, switch to e.HasNoKey() and keep AsNoTracking().
            e.HasKey(x => x.CONTRACTID);

            e.Property(x => x.CONTRACTID).HasColumnName("CONTRACTID").HasMaxLength(100);
            e.Property(x => x.ContractName).HasColumnName("ContractName").HasMaxLength(100);
            e.Property(x => x.ContractType).HasColumnName("ContractType").HasMaxLength(50);
            e.Property(x => x.ContractTypeID).HasColumnName("ContractTypeID");
            e.Property(x => x.FACILITYID).HasColumnName("FACILITYID").HasMaxLength(100);
            e.Property(x => x.Notes).HasColumnName("Notes").HasMaxLength(50);
            e.Property(x => x.Archived).HasColumnName("Archived").HasMaxLength(50);
            e.Property(x => x.EffectiveDate).HasColumnName("EffectiveDate").HasConversion(
            v => v.HasValue ? v.Value.ToString("yyyy-MM-dd") : null,  // Adjust format to your data
            v => string.IsNullOrEmpty(v) ? (DateTime?)null : DateTime.Parse(v)); 
            e.Property(x => x.TerminationDate).HasColumnName("TerminationDate");
            e.Property(x => x.TerminationType).HasColumnName("TerminationType").HasMaxLength(50);
            e.Property(x => x.tablename).HasColumnName("tablename").HasMaxLength(17);
        }
    }
}
