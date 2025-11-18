namespace Symplr.PushContracts.Models
{
    public sealed class SymplrSettings
    {
        public string BaseUrl { get; set; } = "";
        public string AuthPath { get; set; } = "/api/auth/ticket";
        public string PostContractsPath { get; set; } = "/api/contracts/provider";

        public string ClientId { get; set; } = "";
        public string ClientSecret { get; set; } = "";
        public string UserId { get; set; } = "DigitalExperience";
        public string Datasource { get; set; } = "BlueKC";
        public string AccessKey { get; set; } = "";
        public string JsonFolder { get; set; } = "";



        public int RequestTimeoutSeconds { get; set; } = 90;
        public int AuthExpirySkewSeconds { get; set; } = 300;

    }


    public sealed class SqlSettings
    {
        public string ConnectionString { get; set; } = "";
    }

    public sealed class RunSettings
    {
        public int MaxConcurrency { get; set; } = 8;
        public int BoundedCapacity { get; set; } = 256;
        public string LogFile { get; set; } = "logs/symplr_push.log";
    }
}
