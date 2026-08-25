using System;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
	public class RoomTag
	{
		public Guid RoomID { get; set; }
		public virtual string TagID { get; set; }

		// Room and Tag both hold a collection back to RoomTag, so serializing these would cycle.
		[JsonIgnore]
		public Room Room { get; set; }

		[JsonIgnore]
		public virtual Tag	Tag { get; set; }
	}
}

