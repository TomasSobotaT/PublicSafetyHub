using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class PostgreSqlLoggingOptions : IPostgreSqlLoggingOptions
{
    [Required]
    public string ConnectionStringName { get; set; }

    [Range(1, 36500)]
    public int RetentionDays { get; set; }

    [Range(1, 10000)]
    public int BatchSizeLimit { get; set; }

    [Range(1, 1000000)]
    public int QueueLimit { get; set; }

    [Range(1, 3600)]
    public int PeriodSeconds { get; set; }
}
