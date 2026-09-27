using System;
namespace _3DTrackingProducts.Api.Resources
{
    public class TagResource
    {
        public string EPC { get; set; }

        public int CategoryId { get; set; }

        public string? Description { get; set; }
    }

    /// <summary>
    /// What can change about a tag after it is registered. The EPC is not here on purpose: it is the
    /// primary key and the tag's physical identity, so changing it would mean a different tag.
    /// </summary>
    public class TagUpdateResource
    {
        public int CategoryId { get; set; }

        public string? Description { get; set; }
    }
}

