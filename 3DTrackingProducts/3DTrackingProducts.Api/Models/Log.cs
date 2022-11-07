namespace _3DTrackingProducts.Api.Models
{
    public class Log
    {
        public string Id { get; set; }
        public int RSSI { get; set; }
        public string IPAddress { get; set; }
        public double Angle { get; set; }
        public DateTime Timestamp { get; set; }

        public int TagId { get; set; }
        public Tag Tag { get; set; }
    }
}
