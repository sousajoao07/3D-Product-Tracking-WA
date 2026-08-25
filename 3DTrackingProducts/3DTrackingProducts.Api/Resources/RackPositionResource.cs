using System;
namespace _3DTrackingProducts.Api.Resources
{
    public class RackPositionResource
    {
        public int Line { get; set; }
        public int Column { get; set; }
        public float Distance { get; set; }
        public string Epc { get; set; }
        public int RackId { get; set; }
    }
}
