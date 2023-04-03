using System;
using System.ComponentModel.DataAnnotations;

namespace _3DTrackingProducts.Api.Models
{
	public class ControlTag
	{
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();
        [Required]
        public double X_Tag { get; set; }
        [Required]
        public double Y_Tag{ get; set; }
        [Required]
        public bool Origin { get; set; }
        [StringLength(50)]
        public string Description { get; set; }

    }
}

