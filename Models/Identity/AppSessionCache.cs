using System.ComponentModel.DataAnnotations;

namespace UT_WMSDotnet.Models
{
    public class AppSessionCache
    {
        [Key]
        [MaxLength(449)] // Typical max length for cache key in SQL
        public string Id { get; set; } = string.Empty;

        public byte[] Value { get; set; } = Array.Empty<byte>();

        public DateTimeOffset ExpiresAtTime { get; set; }

        public long? SlidingExpirationInSeconds { get; set; }

        public DateTimeOffset? AbsoluteExpiration { get; set; }
    }
}
