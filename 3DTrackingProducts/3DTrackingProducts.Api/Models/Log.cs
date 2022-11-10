using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    public class Log
    {
        [Key]
        public string Id { get; set; }
        [Required]
        public int RSSI { get; set; }
        [Required]
        public string IPAddress { get; set; }
        [Required]
        public double Angle { get; set; }
        [Required]
        public DateTime Timestamp { get; set; }

        public int TagId { get; set; }
      
        [ForeignKey("TagId")]
        [JsonIgnore]
        public virtual Tag Tag { get; set; }
    }
}
