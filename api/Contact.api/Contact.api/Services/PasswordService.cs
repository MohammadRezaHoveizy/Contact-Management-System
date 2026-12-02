using Microsoft.AspNetCore.Identity;
using Contact.api.Models.Table.UserTable;
namespace Contact.api.Services

{
    public class PasswordService
    {
        private readonly PasswordHasher<UserTable> _passwordHasher;
        public PasswordService()
        {
            _passwordHasher = new PasswordHasher<UserTable>();
        }

        public string HashPassword(UserTable user, string password)
        {
            return _passwordHasher.HashPassword(user, password);
        }


        public PasswordVerificationResult VerifyPassword(UserTable user,string hashedPassword,string providedPassword)
        {
            return _passwordHasher.VerifyHashedPassword(
                user,
                hashedPassword,
                providedPassword);
        }
    }
}
