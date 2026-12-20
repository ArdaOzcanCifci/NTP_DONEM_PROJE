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
        // Siralama verilmezse PostgreSQL, guncellenen satiri listenin sonuna atabilir.
        return sorgu.OrderBy(x => EF.Property<int>(x, "Id")).ToList();
    }

    public T? Bul(int id) => _set.Find(id);

    public void Ekle(T varlik)
    {
        _set.Add(varlik);
        _db.SaveChanges();
    }

    // Bul ile okunmus kayda yeni degerleri yazar. Yalnizca bu tablonun alanlari kopyalanir;
    // bagli nesnelere (navigation) dokunulmaz.
    public void Guncelle(T mevcut, T yeni)
    {
        _db.Entry(mevcut).CurrentValues.SetValues(yeni);
        _db.SaveChanges();
    }

    public void Sil(T varlik)
    {
        _set.Remove(varlik);
        _db.SaveChanges();
    }
}