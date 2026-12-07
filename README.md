# Mini E-ticaret ve Sipariş Yönetimi

Ürün kataloğundan ödemeye, sipariş takibinden stok ve raporlamaya kadar bir e-ticaret sitesinin tüm akışını yöneten, katmanlı mimaride geliştirilmiş web uygulaması.

> **EN:** A full-stack e-commerce & order management web app built with ASP.NET Core 8 MVC, EF Core and PostgreSQL in a layered (N-tier) architecture. Features a customer storefront (search, cart, coupons, checkout, reviews, favorites, "frequently bought together" recommendations) and an admin panel (dashboard with charts, order workflow, stock tracking with critical-stock alerts, role management, sales & stock reports).

![.NET](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)
![EF Core](https://img.shields.io/badge/EF%20Core-8-6DB33F)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-14+-4169E1?logo=postgresql&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)

![Vitrin](docs/ekranlar/01-vitrin.jpg)

## Özellikler

**Müşteri tarafı**
- Kayıt, giriş ve şifre sıfırlama (ASP.NET Core Identity)
- Ürün arama, kategori ve fiyat filtresi, sıralama
- Sepet; stoktan fazla ürün eklenemez
- Kupon kodu: yüzde veya tutar indirimi, tarih ve kullanım limiti kontrolü
- 4 adımlı ödeme akışı (ödeme simülasyonu) ve sipariş takibi
- Sipariş iptali ve iade talebi
- **"Bunu alanlar bunu da aldı"** önerileri: geçmiş siparişlerde birlikte satın alınan ürünlere göre hesaplanır
- Yorum ve puan: sadece ürünü satın alıp teslim alan müşteri yorum yapabilir
- Favoriler

**Yönetim paneli (Admin / Personel)**
- Dashboard: ciro, sipariş ve müşteri kartları, satış grafiği, en çok satanlar, kritik stok uyarıları
- Sipariş yönetimi: Beklemede → Onaylandı → Hazırlanıyor → Kargolandı → Teslim Edildi; her adım geçmişe kaydedilir
- Stok girişi, sayım düzeltmesi, stok hareket geçmişi
- Ürün, kategori (alt kategorili) ve kupon yönetimi (CRUD)
- Müşteri listesi ve rol tabanlı kullanıcı yönetimi (Admin, Personel, Müşteri)
- Satış ve stok raporları: Excel (CSV) dışa aktarma, yazdırma veya PDF

## Ekran görüntüleri

| Ürün detayı ve öneriler | Sepet ve kupon |
| --- | --- |
| ![](docs/ekranlar/02-urun-detay-oneri.jpg) | ![](docs/ekranlar/03-sepet-kupon.jpg) |
| **Ödeme** | **Yönetim paneli** |
| ![](docs/ekranlar/04-odeme.jpg) | ![](docs/ekranlar/05-dashboard.jpg) |
| **Sipariş yönetimi** | **Stok takibi** |
| ![](docs/ekranlar/06-siparis-yonetimi.jpg) | ![](docs/ekranlar/07-stok.jpg) |

<details>
<summary>Satış raporu ve ER diyagramı</summary>

![Satış raporu](docs/ekranlar/08-satis-raporu.jpg)
![ER diyagramı](docs/ekranlar/er-diyagrami.png)

</details>

## Mimari

Çok katmanlı (N-tier) mimari ve MVC. Sunum katmanı veri katmanına doğrudan erişmez; tüm bağımlılıklar **constructor injection** ile verilir.

```
ETicaret.sln
├── ETicaret.Common       Ortak tipler: Result<T>, PagedResult, enum'lar, roller, sabitler
├── ETicaret.Data         Entity'ler, AppDbContext (EF Core), bağlantı ayarı, migration'lar
├── ETicaret.DataAccess   Repository arayüzleri ve sınıfları (IProductRepository → ProductRepository), Unit of Work
├── ETicaret.Business     İş kuralları: Katalog, Sepet, Kupon, Sipariş, Stok, Öneri, Rapor servisleri
└── ETicaret.Web          ASP.NET Core MVC: Controller'lar, View'lar, Admin alanı
```

Öne çıkan teknik noktalar:
- **Transaction:** sipariş oluşturma (stok düşme, sipariş kaydı, sepeti boşaltma) tek transaction içinde çalışır.
- **Eşzamanlılık:** stok düşümü atomik olarak `UPDATE … WHERE StokMiktari >= adet` ile yapılır, veritabanında `CHECK (StokMiktari >= 0)` kısıtı vardır. Aynı anda gelen siparişler stoğu eksiye düşüremez.
- **Code First:** şema EF Core migration'larıyla yönetilir.
- **Güvenlik:** şifreler Identity ile hash'lenir; şifre politikası, hesap kilitleme, rol tabanlı yetkilendirme, anti-forgery token ve HTTPS kullanılır.
- **Denetim kaydı:** fiyat, stok ve sipariş durumu değişiklikleri kullanıcı ve tarih bilgisiyle loglanır.

## Kurulum

**Gerekenler:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (veya daha yenisi), [PostgreSQL 14+](https://www.postgresql.org/download/)

1. `ETicaret.Web/appsettings.json` dosyasındaki bağlantı cümlesinde PostgreSQL şifreni yaz:
   ```json
   "DefaultConnection": "Host=localhost;Port=5432;Database=eticaret;Username=postgres;Password=SIFREN"
   ```
2. Veritabanını oluştur:
   ```bash
   dotnet ef database update -p ETicaret.Data -s ETicaret.Web
   ```
   Visual Studio kullanıyorsan Package Manager Console'da şunu çalıştır: `Update-Database -Project ETicaret.Data -StartupProject ETicaret.Web`
3. Uygulamayı çalıştır:
   ```bash
   cd ETicaret.Web
   dotnet run
   ```
   İlk açılışta örnek veriler otomatik yüklenir: 45 ürün, 14 kategori, 200'den fazla sipariş, yorumlar ve kuponlar.

### Demo hesapları

| Rol | E-posta | Şifre |
| --- | --- | --- |
| Admin | admin@eticaret.com | Admin123 |
| Personel | personel@eticaret.com | Personel123 |
| Müşteri | musteri@demo.com | Musteri123 |

- Kuponlar: `HOSGELDIN10` (%10), `KARGO50` (50 ₺), `YAZ20` (süresi dolmuş), `ILK5` (limiti dolmuş)
- Test kartları: `4242 4242 4242 4242` başarılı, `4000 0000 0000 0002` reddedilir

## Geliştiren

**Gülbeyaz Yetim**, Başkent Üniversitesi Bilgisayar Mühendisliği
