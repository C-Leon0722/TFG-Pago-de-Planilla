using Infrastructura.Contexto;
using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.Services
{
    public class ValidationService
    {
        public readonly TFGContext _db;
        public ValidationService(TFGContext db)
        {
            _db = db;
        }

        public static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        public bool IsValidPassword(string password)
        {
            if (password.Length < 8)
                return false;
            bool hasUpper = false, hasLower = false, hasDigit = false, hasSpecial = false;
            foreach (char c in password)
            {
                if (char.IsUpper(c)) hasUpper = true;
                else if (char.IsLower(c)) hasLower = true;
                else if (char.IsDigit(c)) hasDigit = true;
                else if (!char.IsLetterOrDigit(c)) hasSpecial = true;
            }
            return hasUpper && hasLower && hasDigit && hasSpecial;
        }

        public bool CompanyExists(Guid uuid)
        {
            return _db.Companies.Any(c => c.Uuid == uuid);
        }   
    }
}
