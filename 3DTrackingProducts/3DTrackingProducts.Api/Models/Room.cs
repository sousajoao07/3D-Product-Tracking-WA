using System.ComponentModel.DataAnnotations;
using System.Net;

namespace _3DTrackingProducts.Api.Models
{
    public class Room
    {
        [Key]
        public Guid id { get; set; } = Guid.NewGuid();

        public double roomLength { get; set; }

        public double roomWidth { get; set; }

        public string ipAddressAntenna1 { get; set; }

        public double antenna1XPosition { get; set; }

        public string ipAddressAntenna2 { get; set; }

        public double antenna2XPosition { get; set; }

        public byte[] ? image { get; set; }

    }
}
