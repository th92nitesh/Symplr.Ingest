#nullable enable
using Microsoft.EntityFrameworkCore;
using Symplr.PushContracts.Data.Entities;
using Symplr.PushContracts.Models;

namespace Symplr.PushContracts.Data
{
    public sealed class FacilityContractRepository
    {
        private readonly string _conn;
        public FacilityContractRepository(string connectionString) => _conn = connectionString;

        public async Task<List<FacilityContract>> ReadAllFacilityContractAsync()
        {
            using var db = new AppDbContext(_conn);

            var rows = await db.FacilityContracts
                .FromSqlRaw(@"
                    SELECT [CONTRACTID],
                           [ContractName],
                           [ContractType],
                           [ContractTypeID],
                           [FACILITYID],
                           [Notes],
                           [Archived],
                           [EffectiveDate],
                           [TerminationDate],
                           [TerminationType],
                           [tablename]
                    FROM [dbo].[SPAYER_CLNUP_INS_FACILITYCONTRACTS]
                   
            
                        ")
                .AsNoTracking()
                .ToListAsync();

            var _fac = rows.Select(e => new FacilityContract
            {
                ContractId = e.CONTRACTID,
                ContractName = e.ContractName,
                ContractType = e.ContractType,
                ContractTypeID = e.ContractTypeID,
                FacilityId = e.FACILITYID,
                Notes = e.Notes,
                Archived = e.Archived,
                EffectiveDateRaw = e.EffectiveDate?.ToString("yyyy-MM-dd"),
                TerminationDateRaw = e.TerminationDate?.ToString("yyyy-MM-dd"),
                TerminationType = e.TerminationType,
                TableName = string.IsNullOrWhiteSpace(e.tablename) ? "FacilityContracts" : e.tablename
            }).ToList();

            return _fac;
        }
    }
}
