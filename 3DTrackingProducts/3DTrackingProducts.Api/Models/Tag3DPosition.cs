using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
	public class Tag3DPosition
	{
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public string TagEPC { get; set; }

        [ForeignKey("TagEPC")]
        [JsonIgnore]
        public virtual Tag? Tag { get; set; }

        public double x { get; set; }

        public double y { get; set; }

        public double z { get; set; }

        public DateTime DateTime { get; set; } = DateTime.Now;
    
	}
}

