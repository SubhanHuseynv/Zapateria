using Microsoft.AspNetCore.Identity;

namespace Zapateria.Models
{
    public class AppUser : IdentityUser
    {
        public string? FullName { get; set; }
    }
}
