namespace CorePortal.Web.Models;

// Yönetici kullanıcı listesinde parola özeti ve güvenlik alanlarını dışarıda bırakarak gösterilen satır modeli.
public record AdminUserRow(
    string FullName,
    string Email,
    string Department,
    bool EmailConfirmed);
