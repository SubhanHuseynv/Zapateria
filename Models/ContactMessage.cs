namespace Zapateria.Models
{
    // Əlaqə səhifəsindəki formadan gələn müraciət
    public class ContactMessage : BaseEntity
    {
        public string Name { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string? Email { get; set; }
        public string Message { get; set; } = null!;
        public bool IsRead { get; set; }
    }
}
