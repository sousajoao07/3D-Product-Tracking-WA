using System.ComponentModel.DataAnnotations;

namespace _3DTrackingProducts.Api.Models
{
    public class Tag
    {
        [Key]
        [Required]
        public int Id { get; set; }
        [Required]
        public string EPC { get; set; }

        public ICollection<Log> Logs { get; set; }

    }
}
