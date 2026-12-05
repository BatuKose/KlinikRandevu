namespace Entities.Data_Transfer_Objects.User
{
    // Şifre ve refresh token bilerek dışarı verilmez.
    public class UserListeDTO
    {
        public int UserID { get; set; }
        public string UserName { get; set; }
        public string? Email { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string KimlikNumarasi { get; set; }
        public string CepTelefon { get; set; }
        public bool Personel { get; set; }
        public bool AktifMi { get; set; }
    }
}
