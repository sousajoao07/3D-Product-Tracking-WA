using System;
using Microsoft.AspNetCore.Identity;

namespace _3DTrackingProducts.Api.Models.Identity
{
    public class User : IdentityUser<Guid>
    {
        public string FirstName { get; set; }

        public string LastName { get; set; }
    }
}

