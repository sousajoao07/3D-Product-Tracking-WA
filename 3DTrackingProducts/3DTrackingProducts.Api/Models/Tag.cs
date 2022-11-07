namespace _3DTrackingProducts.Api.Models
{
    public class Tag
    {
        public int Id { get; set; }
        public string EPC { get; set; }

        public ICollection<Log> Logs { get; set; }

    }
}
