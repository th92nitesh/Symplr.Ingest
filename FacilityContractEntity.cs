#nullable enable
using System;

namespace Symplr.PushContracts.Data.Entities
{
    public sealed class FacilityContractEntity
    {
        public string CONTRACTID { get; set; }
        public string? ContractName { get; set; }
        public string? ContractType { get; set; }
        public int? ContractTypeID { get; set; }
        public string? FACILITYID { get; set; }
        public string? Notes { get; set; }
        public string? Archived { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public DateTime? TerminationDate { get; set; }
        public string? TerminationType { get; set; }
        public string? tablename { get; set; }
    }
}
