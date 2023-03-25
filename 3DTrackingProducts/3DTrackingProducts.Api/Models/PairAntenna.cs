using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace _3DTrackingProducts.Api.Models
{
    public class PairAntenna
    {
        [Key]
        public Guid Id { get; set; }
        public string antenna01IP { get; set; }
        public int antenna01X { get; set; }
        public int antenna01Y { get; set; }
        public string antenna02IP { get; set; }
        public int antenna02X { get; set; }
        public int antenna02Y { get; set; }

        public Guid idRoom { get; set; }

        [ForeignKey("idRoom")]
        [JsonIgnore]
        public virtual Room ? Room { get; set; }
    }
}
