namespace Contact.api.Models.DTOs
{
    public class UpdateProfileDto
    {
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string? Avatar { get; set; }
    }
}
