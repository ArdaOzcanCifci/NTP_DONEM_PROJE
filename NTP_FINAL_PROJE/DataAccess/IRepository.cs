namespace NTP_FINAL_PROJE.DataAccess;

// Generic depo arayuzu: tum varliklar icin ortak CRUD sozlesmesi.
public interface IRepository<T> where T : class
{
    List<T> Listele(params string[] dahilEdilecekler);
    T? Bul(int id);
    void Ekle(T varlik);
    void Guncelle(T mevcut, T yeni);
    void Sil(T varlik);
}