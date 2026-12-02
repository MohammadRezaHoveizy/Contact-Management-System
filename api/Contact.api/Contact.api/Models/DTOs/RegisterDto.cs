using System.ComponentModel.DataAnnotations;

namespace Contact.api.Models.DTOs
{
    public class RegisterDto
    {
        [Required]
        [MaxLength(32)]
        public string UserName { get; set; }

        public string Password { get; set; }

        [Required]
        [MaxLength(32)]
        public string FullName { get; set; }

    }
}
