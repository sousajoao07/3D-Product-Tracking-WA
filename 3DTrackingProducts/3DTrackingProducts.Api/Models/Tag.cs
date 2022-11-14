using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    public class Tag
    {
        [Key]
        [Required]
        public string EPC { get; set; }

        [JsonIgnore]
        public DateTime DateRegistered { get; set; } = DateTime.Now;

        [JsonIgnore]
        public virtual ICollection<Log> Logs { get; set; } = new List<Log>();

    }
}
