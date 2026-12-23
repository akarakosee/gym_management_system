using System.Collections.Generic;

namespace FitnessCenter.Web.Models
{
    public class UserModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string BirthDate { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        
        // Vücut Ölçüleri
        public double? Weight { get; set; } // Kilo (kg)
        public double? Height { get; set; } // Boy (cm)
        public double? BodyFatPercentage { get; set; } // Yağ Oranı (%)
        
        // Üyelik Tipi
        public string MembershipType { get; set; } = "Normal"; // Normal veya Premium
        public bool PendingUpgrade { get; set; } = false; // Premium yükseltme bekliyor mu
        public string? UpgradeRequestDate { get; set; } // Yükseltme talep tarihi
        
        // Üyelik Durumu
        public bool IsActive { get; set; } = true; // Aktif/Pasif durumu
        public string? JoinDate { get; set; } // Kayıt tarihi
    }

    public class UsersData
    {
        public List<UserModel> Admins { get; set; } = new();
        public List<UserModel> Members { get; set; } = new();
    }
}
