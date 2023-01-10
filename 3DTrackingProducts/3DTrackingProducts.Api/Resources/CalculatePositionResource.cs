namespace _3DTrackingProducts.Api.Resources
{
    public class CalculatePositionResource
    {
        public string epc { get; set; }
        
        public string ipaddress1 { get; set; }
        
        public string ipaddress2 { get; set; }

        public int dist_readers { get; set; } = 0;

        public int real_x { get; set; } = 0;

        public int real_y { get; set; } = 0;
    }
}
