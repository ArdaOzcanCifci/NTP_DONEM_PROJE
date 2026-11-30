using Microsoft.EntityFrameworkCore;

namespace NTP_FINAL_PROJE.DataAccess;

public class Repository<T> : IRepository<T> where T : class
{
    private readonly AppDbContext _db;
    private readonly DbSet<T> _set;

    public Repository(AppDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    public List<T> Listele(params string[] dahilEdilecekler)
    {
        IQueryable<T> sorgu = _set.AsNoTracking();
        foreach (string dahil in dahilEdilecekler)
            sorgu = sorgu.Include(dahil);
        return sorgu.ToList();
    }

    public T? Bul(int id) => _set.Find(id);

    public void Ekle(T varlik)
    {
        _set.Add(varlik);
        _db.SaveChanges();
    }

    public void Guncelle(T varlik)
    {
        _set.Update(varlik);
        _db.SaveChanges();
    }

    public void Sil(T varlik)
    {
        _set.Remove(varlik);
        _db.SaveChanges();
    }
}