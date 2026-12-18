using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Auth;

// Identity'nin varsayılan İngilizce hata metinlerini Türkçeye çevirir (kayıt, hekim hesabı oluşturma vb.).
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName)
        => new() { Code = nameof(DuplicateUserName), Description = "Bu e-posta adresiyle zaten bir hesap var." };
    public override IdentityError DuplicateEmail(string email)
        => new() { Code = nameof(DuplicateEmail), Description = "Bu e-posta adresiyle zaten bir hesap var." };
    public override IdentityError InvalidUserName(string? userName)
        => new() { Code = nameof(InvalidUserName), Description = "Kullanıcı adı geçersiz." };
    public override IdentityError InvalidEmail(string? email)
        => new() { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi girin." };
    public override IdentityError PasswordTooShort(int length)
        => new() { Code = nameof(PasswordTooShort), Description = $"Parola en az {length} karakter olmalıdır." };
    public override IdentityError PasswordMismatch()
        => new() { Code = nameof(PasswordMismatch), Description = "Parola hatalı." };
    public override IdentityError DefaultError()
        => new() { Code = nameof(DefaultError), Description = "Beklenmeyen bir hata oluştu." };
}
