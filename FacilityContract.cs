#nullable enable
using System.Text.Json.Serialization;

namespace Symplr.PushContracts.Models
{
    public sealed class FacilityContract
    {
        [JsonPropertyName("archived")] public string? Archived { get; set; }
        [JsonPropertyName("contractID")] public string? ContractId { get; set; }
        [JsonPropertyName("contractName")] public string? ContractName { get; set; }
        [JsonPropertyName("contractTypeName")] public string? ContractType { get; set; }
        [JsonPropertyName("contractTypeID")] public int? ContractTypeID { get; set; }
        [JsonPropertyName("providerID")] public string? FacilityId { get; set; }
        [JsonPropertyName("notes")] public string? Notes { get; set; }
        [JsonPropertyName("effectiveDate")] public string? EffectiveDateRaw { get; set; }
        [JsonPropertyName("terminationDate")] public string? TerminationDateRaw { get; set; }
        [JsonPropertyName("terminationType")] public string? TerminationType { get; set; }
        [JsonPropertyName("tableName")] public string? TableName { get; set; } = "FacilityContracts";
    }
}
