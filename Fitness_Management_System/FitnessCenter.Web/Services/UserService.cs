using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Models;
using FitnessCenter.Web.Helpers;

namespace FitnessCenter.Web.Services
{
    public class UserService
    {
        private readonly FitnessDbContext _context;

        public UserService(FitnessDbContext context)
        {
            _context = context;
        }

        public (UserModel? user, string role) ValidateLogin(string email, string password)
        {
            var dbUser = _context.Users.FirstOrDefault(u => 
                u.Email.ToLower() == email.ToLower());
            
            if (dbUser == null) return (null, string.Empty);
            
            // Şifre doğrulaması yapıyorum
            if (!PasswordHasher.VerifyPassword(password, dbUser.PasswordHash))
            {
                return (null, string.Empty);
            }
            
            if (PasswordHasher.NeedsRehash(dbUser.PasswordHash))
            {
                dbUser.PasswordHash = PasswordHasher.HashPassword(password);
                dbUser.UpdatedAt = DateTime.UtcNow;
                _context.SaveChanges();
            }
            
            return (MapToUserModel(dbUser), dbUser.Role);
        }

        public bool EmailExists(string email)
        {
            return _context.Users.Any(u => u.Email.ToLower() == email.ToLower());
        }

        public void RegisterMember(string email, string password, string name)
        {
            var user = new User
            {
                Email = email,
                PasswordHash = PasswordHasher.HashPassword(password),
                Name = name,
                Role = "Member",
                IsActive = true,
                MembershipType = "Normal",
                JoinDate = DateOnly.FromDateTime(DateTime.Today)
            };
            
            _context.Users.Add(user);
            _context.SaveChanges();
        }
        
        public UserModel? GetMemberByEmail(string email)
        {
            var user = _context.Users.FirstOrDefault(u => 
                u.Email.ToLower() == email.ToLower());
            return user != null ? MapToUserModel(user) : null;
        }

        public int? GetUserIdByEmail(string email)
        {
            return _context.Users
                .Where(u => u.Email.ToLower() == email.ToLower())
                .Select(u => (int?)u.Id)
                .FirstOrDefault();
        }
        
        
        public bool UpdateMemberProfile(string email, string name, string phone, string birthDate, double? weight, double? height, double? bodyFatPercentage)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            if (user == null) return false;
            
            user.Name = name;
            user.Phone = phone;
            user.BirthDate = string.IsNullOrEmpty(birthDate) ? null : DateOnly.Parse(birthDate);
            user.WeightKg = weight.HasValue ? (decimal)weight.Value : null;
            user.HeightCm = height.HasValue ? (decimal)height.Value : null;
            user.BodyFatPct = bodyFatPercentage.HasValue ? (decimal)bodyFatPercentage.Value : null;
            
            _context.SaveChanges();
            return true;
        }
        
        public (bool success, string message) RequestUpgrade(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (user.MembershipType == "Premium") return (false, "Zaten Premium üyesiniz.");
            if (user.PendingUpgrade) return (false, "Zaten bekleyen bir yükseltme talebiniz var.");
            
            user.PendingUpgrade = true;
            user.UpgradeRequestAt = DateTime.UtcNow;
            _context.SaveChanges();
            
            return (true, "Premium üyelik talebiniz alındı. Admin onayı bekleniyor.");
        }
        
        public (bool success, string message) CancelUpgradeRequest(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (!user.PendingUpgrade) return (false, "Bekleyen yükseltme talebi yok.");
            
            user.PendingUpgrade = false;
            user.UpgradeRequestAt = null;
            _context.SaveChanges();
            
            return (true, "Premium üyelik talebiniz iptal edildi.");
        }
        
        public (bool success, string message) Downgrade(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (user.MembershipType == "Normal") return (false, "Zaten Normal üyeliktesiniz.");
            
            user.MembershipType = "Normal";
            user.PendingUpgrade = false;
            user.UpgradeRequestAt = null;
            _context.SaveChanges();
            
            return (true, "Normal üyeliğe geçiş yapıldı.");
        }
        
        public List<UserModel> GetPendingUpgradeRequests()
        {
            return _context.Users
                .Where(u => u.PendingUpgrade && u.Role == "Member")
                .Select(u => MapToUserModel(u))
                .ToList();
        }
        
        public (bool success, string message) ApproveUpgrade(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (!user.PendingUpgrade) return (false, "Bekleyen yükseltme talebi yok.");
            
            user.MembershipType = "Premium";
            user.PendingUpgrade = false;
            user.UpgradeRequestAt = null;
            _context.SaveChanges();
            
            return (true, $"{user.Name} Premium üyeliğe yükseltildi.");
        }
        
        public (bool success, string message) RejectUpgrade(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (!user.PendingUpgrade) return (false, "Bekleyen yükseltme talebi yok.");
            
            user.PendingUpgrade = false;
            user.UpgradeRequestAt = null;
            _context.SaveChanges();
            
            return (true, $"{user.Name} yükseltme talebi reddedildi.");
        }
        
        public (bool success, string message) SetMemberInactive(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (!user.IsActive) return (false, "Üye zaten pasif durumda.");
            
            user.IsActive = false;
            _context.SaveChanges();
            
            return (true, $"{user.Name} pasif duruma alındı.");
        }
        
        public (bool success, string message) SetMemberActive(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            if (user.IsActive) return (false, "Üye zaten aktif durumda.");
            
            user.IsActive = true;
            _context.SaveChanges();
            
            return (true, $"{user.Name} aktif duruma alındı.");
        }
        
        public (bool success, string message) DeleteMember(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Üye bulunamadı.");
            
            var memberName = user.Name;
            _context.Users.Remove(user);
            _context.SaveChanges();
            
            return (true, $"{memberName} kalıcı olarak silindi.");
        }
        
        public bool IsMemberActive(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            return user?.IsActive ?? false;
        }
        
        public (bool success, string message) AddMember(UserModel newMember)
        {
            if (_context.Users.Any(u => u.Email.ToLower() == newMember.Email.ToLower()))
            {
                return (false, "Bu e-posta adresi zaten kullanılıyor.");
            }
            
            var user = new User
            {
                Email = newMember.Email,
                PasswordHash = newMember.Password,
                Name = newMember.Name,
                Phone = newMember.Phone,
                BirthDate = string.IsNullOrEmpty(newMember.BirthDate) ? null : DateOnly.Parse(newMember.BirthDate),
                Role = "Member",
                WeightKg = newMember.Weight.HasValue ? (decimal)newMember.Weight.Value : null,
                HeightCm = newMember.Height.HasValue ? (decimal)newMember.Height.Value : null,
                BodyFatPct = newMember.BodyFatPercentage.HasValue ? (decimal)newMember.BodyFatPercentage.Value : null,
                MembershipType = newMember.MembershipType ?? "Normal",
                IsActive = true,
                JoinDate = DateOnly.FromDateTime(DateTime.Today)
            };
            
            _context.Users.Add(user);
            _context.SaveChanges();
            
            return (true, $"{newMember.Name} başarıyla eklendi.");
        }
        
        public (bool success, string message) ChangePassword(string email, string currentPassword, string newPassword)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());
            
            if (user == null) return (false, "Kullanıcı bulunamadı.");
            
            if (!PasswordHasher.VerifyPassword(currentPassword, user.PasswordHash)) 
                return (false, "Mevcut şifre yanlış.");
            
            user.PasswordHash = PasswordHasher.HashPassword(newPassword);
            user.UpdatedAt = DateTime.UtcNow;
            _context.SaveChanges();
            
            return (true, "Şifreniz başarıyla değiştirildi.");
        }

        public List<UserModel> GetAllMembers()
        {
            return _context.Users
                .Where(u => u.Role == "Member")
                .Select(u => MapToUserModel(u))
                .ToList();
        }

        private static UserModel MapToUserModel(User user)
        {
            return new UserModel
            {
                Email = user.Email,
                Password = user.PasswordHash,
                Name = user.Name,
                Phone = user.Phone ?? "",
                BirthDate = user.BirthDate?.ToString("yyyy-MM-dd") ?? "",
                Role = user.Role,
                Weight = user.WeightKg.HasValue ? (double)user.WeightKg.Value : null,
                Height = user.HeightCm.HasValue ? (double)user.HeightCm.Value : null,
                BodyFatPercentage = user.BodyFatPct.HasValue ? (double)user.BodyFatPct.Value : null,
                MembershipType = user.MembershipType,
                PendingUpgrade = user.PendingUpgrade,
                UpgradeRequestDate = user.UpgradeRequestAt?.ToString("yyyy-MM-dd HH:mm"),
                IsActive = user.IsActive,
                JoinDate = user.JoinDate.ToString("yyyy-MM-dd")
            };
        }
    }
}
