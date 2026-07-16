using Microsoft.AspNetCore.Identity;

namespace SmartRecruit.Web.Data.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = "";
        public DateTime? LastLoginAt { get; set; }
    }
}