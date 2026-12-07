using ETicaret.Data.Context;
using ETicaret.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Business;

/// <summary>
/// NFR-25: İlk çalıştırmada veritabanını oluşturur; rolleri, demo hesapları ve örnek verileri ekler.
/// Örnek siparişler "Bunu alanlar bunu da aldı" önerisi ve dashboard grafikleri için anlamlı veri üretir.
/// </summary>
public class DbInitializer
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _users;
    private readonly RoleManager<IdentityRole> _roles;

    public DbInitializer(AppDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole> roles)
    {
        _db = db;
        _users = users;
        _roles = roles;
    }

    public async Task InitializeAsync()
    {
        // Migration varsa uygula, yoksa şemayı doğrudan oluştur
        if (_db.Database.GetMigrations().Any()) await _db.Database.MigrateAsync();
        else await _db.Database.EnsureCreatedAsync();

        foreach (var r in new[] { Roles.Admin, Roles.Personel, Roles.Musteri })
            if (!await _roles.RoleExistsAsync(r)) await _roles.CreateAsync(new IdentityRole(r));

        await KullaniciAsync("admin@eticaret.com", "Admin123", "Sistem", "Yöneticisi", Roles.Admin);
        await KullaniciAsync("personel@eticaret.com", "Personel123", "Depo", "Sorumlusu", Roles.Personel);
        var demo = await KullaniciAsync("musteri@demo.com", "Musteri123", "Demo", "Müşteri", Roles.Musteri);

        if (await _db.Products.AnyAsync()) return;
        await OrnekVeriAsync(demo);
    }

    private async Task<AppUser> KullaniciAsync(string email, string sifre, string ad, string soyad, string rol)
    {
        var u = await _users.FindByEmailAsync(email);
        if (u != null) return u;
        u = new AppUser { UserName = email, Email = email, EmailConfirmed = true, Ad = ad, Soyad = soyad, KayitTarihi = DateTime.Now.AddMonths(-7) };
        var r = await _users.CreateAsync(u, sifre);
        if (!r.Succeeded) throw new InvalidOperationException(string.Join(", ", r.Errors.Select(e => e.Description)));
        await _users.AddToRoleAsync(u, rol);
        return u;
    }

    private async Task OrnekVeriAsync(AppUser demo)
    {
        // ---- Kategoriler ----
        var elektronik = new Category { Ad = "Elektronik" };
        var telefonAks = new Category { Ad = "Telefon Aksesuarları", UstKategori = elektronik };
        var bilgisayar = new Category { Ad = "Bilgisayar", UstKategori = elektronik };
        var spor = new Category { Ad = "Spor & Outdoor" };
        var ev = new Category { Ad = "Ev & Yaşam" };
        var kitap = new Category { Ad = "Kitap & Kırtasiye" };
        var moda = new Category { Ad = "Moda" };
        var kadin = new Category { Ad = "Kadın Giyim", UstKategori = moda };
        var erkek = new Category { Ad = "Erkek Giyim", UstKategori = moda };
        var ayakkabiKat = new Category { Ad = "Ayakkabı", UstKategori = moda };
        var kozmetik = new Category { Ad = "Kozmetik" };
        var cilt = new Category { Ad = "Cilt Bakımı", UstKategori = kozmetik };
        var makyaj = new Category { Ad = "Makyaj", UstKategori = kozmetik };
        var parfum = new Category { Ad = "Parfüm", UstKategori = kozmetik };
        _db.Categories.AddRange(moda, kadin, erkek, ayakkabiKat, kozmetik, cilt, makyaj, parfum, elektronik, telefonAks, bilgisayar, spor, ev, kitap);

        // ---- Ürünler ----  (ad, kategori, fiyat, stok, kritik, açıklama)
        Product U(string ad, Category k, decimal fiyat, int stok, string sku, string aciklama, int kritik = 5, int gunOnce = 60) =>
            new() { Ad = ad, Kategori = k, Fiyat = fiyat, StokMiktari = stok, SKU = sku, Aciklama = aciklama, KritikStok = kritik, EklenmeTarihi = DateTime.Now.AddDays(-gunOnce) };

        var p = new Dictionary<string, Product>
        {
            ["kilif"] = U("Şeffaf Silikon Telefon Kılıfı", telefonAks, 149.90m, 120, "TEL-001", "Darbe emici köşeli, sararmayan şeffaf silikon kılıf.", 10, 150),
            ["cam"] = U("Temperli Ekran Koruyucu Cam", telefonAks, 99.90m, 4, "TEL-002", "9H sertlikte, kolay uygulama aparatlı ekran koruyucu.", 10, 150),
            ["kablo"] = U("USB-C Hızlı Şarj Kablosu 1 m", telefonAks, 129.90m, 85, "TEL-003", "60W destekli, örgülü dayanıklı kablo.", 10, 140),
            ["adaptor"] = U("20W Hızlı Şarj Adaptörü", telefonAks, 349.90m, 40, "TEL-004", "PD 3.0 destekli, aşırı ısınma korumalı adaptör.", 5, 140),
            ["powerbank"] = U("10.000 mAh Powerbank", telefonAks, 599.90m, 25, "TEL-005", "Çift çıkışlı, LED göstergeli taşınabilir şarj cihazı.", 5, 90),
            ["kulaklik"] = U("Kablosuz Bluetooth Kulaklık", telefonAks, 899.90m, 3, "TEL-006", "30 saat pil ömrü, aktif gürültü engelleme.", 5, 80),
            ["mouse"] = U("Kablosuz Optik Mouse", bilgisayar, 279.90m, 60, "PC-001", "Sessiz tıklama, 1600 DPI, 12 ay pil ömrü.", 8, 160),
            ["mousepad"] = U("Bilek Destekli Mousepad", bilgisayar, 159.90m, 70, "PC-002", "Jel bilek destekli, kaymaz taban.", 8, 160),
            ["canta"] = U("15.6\" Laptop Sırt Çantası", bilgisayar, 749.90m, 18, "PC-003", "Su itici kumaş, USB şarj portlu, laptop bölmeli.", 5, 120),
            ["klavye"] = U("Mekanik Klavye (Türkçe Q)", bilgisayar, 1499.90m, 12, "PC-004", "Kırmızı switch, RGB aydınlatma, Türkçe Q dizilim.", 4, 100),
            ["stand"] = U("Alüminyum Laptop Standı", bilgisayar, 449.90m, 30, "PC-005", "6 kademe yükseklik ayarlı, katlanabilir stand.", 5, 70),
            ["webcam"] = U("1080p Web Kamerası", bilgisayar, 899.90m, 0, "PC-006", "Dahili mikrofonlu, otomatik ışık düzeltmeli kamera.", 3, 50),
            ["ayakkabi"] = U("Erkek Koşu Ayakkabısı", ayakkabiKat, 1899.90m, 22, "SPR-001", "Nefes alan file yüzey, yastıklamalı taban.", 5, 130),
            ["corap"] = U("Spor Çorap 3'lü Paket", spor, 129.90m, 150, "SPR-002", "Ter emici pamuklu, takviyeli topuk.", 15, 130),
            ["matara"] = U("Çelik Termos Matara 750 ml", spor, 399.90m, 45, "SPR-003", "Soğuğu 24, sıcağı 12 saat korur.", 5, 110),
            ["mat"] = U("Kaymaz Yoga Matı 6 mm", spor, 349.90m, 35, "SPR-004", "TPE malzeme, taşıma askılı.", 5, 100),
            ["dambil"] = U("Ayarlanabilir Dambıl Seti 10 kg", spor, 999.90m, 6, "SPR-005", "Plakalı, kaymaz tutacaklı dambıl seti.", 5, 60),
            ["kupa"] = U("Seramik Kupa 2'li Set", ev, 189.90m, 80, "EV-001", "Bulaşık makinesine uygun, 350 ml.", 10, 120),
            ["french"] = U("French Press 600 ml", ev, 329.90m, 25, "EV-002", "Isıya dayanıklı cam, paslanmaz çelik süzgeç.", 5, 120),
            ["kahve"] = U("Filtre Kahve 500 g", ev, 249.90m, 90, "EV-003", "Orta kavrum, Kolombiya çekirdeği.", 15, 110),
            ["lamba"] = U("LED Masa Lambası", ev, 429.90m, 28, "EV-004", "3 renk tonu, dokunmatik dimmer.", 5, 90),
            ["defter"] = U("Noktalı Defter A5", kitap, 119.90m, 100, "KIT-001", "160 sayfa, 100 g/m² kağıt, sert kapak.", 10, 140),
            ["kalem"] = U("Jel Kalem 5'li Set", kitap, 89.90m, 140, "KIT-002", "0.5 mm uç, hızlı kuruyan mürekkep.", 15, 140),
            ["planlayici"] = U("2027 Haftalık Planlayıcı", kitap, 229.90m, 55, "KIT-003", "Haftalık plan, hedef ve alışkanlık takibi sayfaları.", 10, 20),

            // ---- Moda ----
            ["elbise"] = U("Çiçek Desenli Midi Elbise", kadin, 899.90m, 30, "MDA-001", "Viskon kumaş, kruvaze yaka, belden kuşaklı midi boy elbise.", 5, 45),
            ["abiye"] = U("Saten Abiye Elbise", kadin, 1499.90m, 8, "MDA-002", "İnce askılı, yırtmaç detaylı saten abiye. Davet ve düğünler için.", 3, 30),
            ["trenckot"] = U("Kadın Kemerli Trençkot", kadin, 1799.90m, 12, "MDA-003", "Su itici gabardin kumaş, çift düğmeli klasik kesim.", 3, 60),
            ["bluz"] = U("Saten Gömlek Bluz", kadin, 549.90m, 40, "MDA-004", "Yumuşak dokulu saten, düğmeli manşet.", 5, 50),
            ["tisort"] = U("Basic Pamuklu Tişört", erkek, 249.90m, 120, "MDA-101", "%100 pamuk, bisiklet yaka, regular fit.", 15, 120),
            ["kot"] = U("Slim Fit Kot Pantolon", erkek, 799.90m, 45, "MDA-102", "Esnek denim, 5 cep, slim fit kesim.", 8, 110),
            ["sweatshirt"] = U("Kapüşonlu Sweatshirt", erkek, 599.90m, 40, "MDA-103", "İçi şardonlu, kanguru cepli, unisex kalıp.", 5, 90),
            ["gomlek"] = U("Oxford Erkek Gömlek", erkek, 649.90m, 35, "MDA-104", "Pamuklu oxford kumaş, düğmeli yaka.", 5, 80),
            ["sneaker"] = U("Beyaz Deri Sneaker", ayakkabiKat, 1299.90m, 35, "AYK-001", "Hakiki deri, ortopedik taban, unisex.", 5, 100),
            ["topuklu"] = U("Kadın Stiletto Topuklu Ayakkabı", ayakkabiKat, 1099.90m, 4, "AYK-002", "9 cm ince topuk, sivri burun, rugan.", 5, 40),
            ["bot"] = U("Erkek Deri Bot", ayakkabiKat, 2199.90m, 15, "AYK-003", "Su geçirmez hakiki deri, kauçuk taban.", 4, 70),
            ["babet"] = U("Kadın Babet", ayakkabiKat, 649.90m, 25, "AYK-004", "Yumuşak iç taban, fiyonk detaylı.", 5, 55),

            // ---- Kozmetik ----
            ["nemlendirici"] = U("Hyaluronik Asitli Nemlendirici 50 ml", cilt, 389.90m, 60, "KZM-001", "Tüm cilt tipleri için, yağsız formül.", 10, 90),
            ["serum"] = U("C Vitamini Serum 30 ml", cilt, 449.90m, 50, "KZM-002", "%15 C vitamini, aydınlatıcı etki.", 10, 80),
            ["gunes"] = U("SPF 50 Güneş Kremi", cilt, 329.90m, 70, "KZM-003", "Yüksek koruma, beyaz iz bırakmaz.", 10, 60),
            ["temizleyici"] = U("Yüz Temizleme Jeli 200 ml", cilt, 219.90m, 80, "KZM-004", "Sabunsuz, pH dengeli temizleyici.", 10, 100),
            ["ruj"] = U("Mat Ruj – Nude", makyaj, 279.90m, 55, "KZM-101", "Uzun süre kalıcı, kurutmayan mat formül.", 8, 70),
            ["maskara"] = U("Hacim Veren Maskara", makyaj, 299.90m, 45, "KZM-102", "Topaklanmayan, suya dayanıklı.", 8, 70),
            ["fondoten"] = U("Likit Fondöten 30 ml", makyaj, 499.90m, 3, "KZM-103", "Orta kapatıcılık, doğal bitiş.", 5, 50),
            ["parfumK"] = U("Kadın Parfüm EDP 50 ml", parfum, 1599.90m, 18, "KZM-201", "Çiçeksi ve odunsu notalar.", 4, 60),
            ["parfumE"] = U("Erkek Parfüm EDT 100 ml", parfum, 1399.90m, 20, "KZM-202", "Ferah, baharatlı notalar.", 4, 60)
        };
        _db.Products.AddRange(p.Values);
        await _db.SaveChangesAsync();

        foreach (var urun in p.Values)
            _db.StockMovements.Add(new StockMovement { ProductId = urun.Id, Tur = StockMovementType.Giris, Miktar = urun.StokMiktari, Aciklama = "İlk stok", Tarih = urun.EklenmeTarihi });

        // ---- Kuponlar ----
        _db.Coupons.AddRange(
            new Coupon { Kod = "HOSGELDIN10", IndirimTuru = DiscountType.Yuzde, Deger = 10, MinSepetTutari = 200, BaslangicTarihi = DateTime.Today.AddMonths(-1), BitisTarihi = DateTime.Today.AddMonths(6), KullanimLimiti = 1000 },
            new Coupon { Kod = "KARGO50", IndirimTuru = DiscountType.Tutar, Deger = 50, MinSepetTutari = 300, BaslangicTarihi = DateTime.Today.AddMonths(-1), BitisTarihi = DateTime.Today.AddMonths(3), KullanimLimiti = 500 },
            new Coupon { Kod = "YAZ20", IndirimTuru = DiscountType.Yuzde, Deger = 20, MinSepetTutari = 0, BaslangicTarihi = DateTime.Today.AddMonths(-6), BitisTarihi = DateTime.Today.AddMonths(-3), KullanimLimiti = 100 },
            new Coupon { Kod = "ILK5", IndirimTuru = DiscountType.Tutar, Deger = 100, MinSepetTutari = 500, BaslangicTarihi = DateTime.Today.AddMonths(-2), BitisTarihi = DateTime.Today.AddMonths(2), KullanimLimiti = 5, KullanimSayisi = 5 });

        // ---- Örnek müşteriler ----
        var isimler = new[] { ("Ayşe", "Kaya"), ("Mehmet", "Demir"), ("Zeynep", "Çelik"), ("Can", "Yılmaz"), ("Elif", "Şahin"), ("Burak", "Arslan"), ("Selin", "Koç"), ("Emre", "Aydın") };
        var musteriler = new List<AppUser> { demo };
        int n = 1;
        foreach (var (ad, soyad) in isimler)
            musteriler.Add(await KullaniciAsync($"musteri{n++}@demo.com", "Musteri123", ad, soyad, Roles.Musteri));

        var iller = new[] { ("Ankara", "Çankaya"), ("İstanbul", "Kadıköy"), ("İzmir", "Bornova"), ("Bursa", "Nilüfer"), ("Antalya", "Muratpaşa") };
        var adresler = new Dictionary<string, Address>();
        for (int i = 0; i < musteriler.Count; i++)
        {
            var (il, ilce) = iller[i % iller.Length];
            var a = new Address { UserId = musteriler[i].Id, Baslik = "Ev", AdSoyad = musteriler[i].AdSoyad, Telefon = $"0555 {100 + i:000} 00 {10 + i:00}", Il = il, Ilce = ilce, AcikAdres = $"Örnek Mah. {i + 1}. Sokak No:{i + 3}" };
            _db.Addresses.Add(a);
            adresler[musteriler[i].Id] = a;
        }
        await _db.SaveChangesAsync();

        // ---- Birlikte alınan ürün grupları (öneri sisteminin öğreneceği örüntüler) ----
        var sepetler = new[]
        {
            new[] { "kilif", "cam" }, new[] { "kilif", "cam", "kablo" }, new[] { "kablo", "adaptor" },
            new[] { "kilif", "cam", "adaptor" }, new[] { "powerbank", "kablo" }, new[] { "kulaklik", "powerbank" },
            new[] { "mouse", "mousepad" }, new[] { "canta", "mouse" }, new[] { "klavye", "mouse", "mousepad" },
            new[] { "stand", "klavye" }, new[] { "canta", "stand", "mouse" },
            new[] { "ayakkabi", "corap" }, new[] { "ayakkabi", "corap", "matara" }, new[] { "mat", "matara" }, new[] { "dambil", "mat" },
            new[] { "french", "kahve" }, new[] { "kupa", "kahve" }, new[] { "french", "kahve", "kupa" }, new[] { "lamba", "defter" },
            new[] { "defter", "kalem" }, new[] { "planlayici", "kalem", "defter" }, new[] { "kilif" }, new[] { "ayakkabi" }, new[] { "klavye" },
            // moda
            new[] { "elbise", "topuklu" }, new[] { "abiye", "topuklu" }, new[] { "elbise", "babet" }, new[] { "abiye", "topuklu", "parfumK" },
            new[] { "trenckot", "bluz" }, new[] { "bluz", "babet" }, new[] { "tisort", "kot" }, new[] { "tisort", "kot", "sneaker" },
            new[] { "sweatshirt", "tisort" }, new[] { "kot", "sneaker" }, new[] { "gomlek", "kot", "bot" }, new[] { "bot", "kot" }, new[] { "elbise" }, new[] { "sneaker" },
            // kozmetik
            new[] { "nemlendirici", "serum" }, new[] { "temizleyici", "nemlendirici" }, new[] { "temizleyici", "nemlendirici", "serum" },
            new[] { "nemlendirici", "gunes" }, new[] { "serum", "gunes" }, new[] { "ruj", "maskara" }, new[] { "fondoten", "maskara" },
            new[] { "ruj", "maskara", "fondoten" }, new[] { "parfumE", "gomlek" }, new[] { "parfumK" }, new[] { "ruj" }
        };

        var rnd = new Random(42);
        var siparisler = new List<Order>();
        for (int i = 0; i < 220; i++)
        {
            var gunOnce = (int)Math.Floor(Math.Pow(rnd.NextDouble(), 1.6) * 175); // son günlerde daha yoğun
            var tarih = DateTime.Today.AddDays(-gunOnce).AddHours(9 + rnd.Next(13)).AddMinutes(rnd.Next(60));
            if (tarih > DateTime.Now) tarih = DateTime.Now.AddMinutes(-rnd.Next(5, 180)); // gelecekte sipariş olmasın
            var musteri = musteriler[rnd.Next(1, musteriler.Count)];
            var grup = sepetler[rnd.Next(sepetler.Length)];
            siparisler.Add(SiparisOlustur(musteri, adresler[musteri.Id], grup.Select(k => p[k]), tarih, gunOnce, rnd, i));
        }

        // Demo müşterinin teslim edilmiş siparişleri: sunumda yorum yapma özelliği gösterilebilsin
        siparisler.Add(SiparisOlustur(demo, adresler[demo.Id], new[] { p["ayakkabi"], p["corap"] }, DateTime.Today.AddDays(-20).AddHours(14), 20, rnd, 900));
        siparisler.Add(SiparisOlustur(demo, adresler[demo.Id], new[] { p["french"], p["kahve"] }, DateTime.Today.AddDays(-9).AddHours(11), 9, rnd, 901));
        siparisler.Add(SiparisOlustur(demo, adresler[demo.Id], new[] { p["kilif"], p["cam"] }, DateTime.Today.AddDays(-1).AddHours(16), 1, rnd, 902));

        _db.Orders.AddRange(siparisler);
        await _db.SaveChangesAsync();

        // ---- Demo müşterinin favorileri ----
        foreach (var k in new[] { "elbise", "sneaker", "parfumK", "serum" })
            _db.Favorites.Add(new Favorite { UserId = demo.Id, ProductId = p[k].Id });

        // ---- Örnek yorumlar ----
        var yorumlar = new[]
        {
            (5, "Çok kaliteli, kesinlikle tavsiye ederim."), (4, "Fiyatına göre gayet iyi, kargo hızlıydı."),
            (5, "Beklediğimden de iyi çıktı."), (3, "İdare eder, paketleme daha iyi olabilirdi."), (4, "Ürün açıklamadaki gibi, memnunum.")
        };
        var teslimKalemler = await _db.OrderItems.Include(i => i.Order)
            .Where(i => i.Order!.Durum == OrderStatus.TeslimEdildi && i.Order.UserId != demo.Id).ToListAsync();
        foreach (var kalem in teslimKalemler.Where((_, idx) => idx % 3 == 0))
        {
            var (puan, metin) = yorumlar[rnd.Next(yorumlar.Length)];
            _db.Reviews.Add(new Review { ProductId = kalem.ProductId, UserId = kalem.Order!.UserId, OrderItemId = kalem.Id, Puan = puan, Yorum = metin, Tarih = kalem.Order.Tarih.AddDays(5) });
        }
        await _db.SaveChangesAsync();
    }

    private static Order SiparisOlustur(AppUser musteri, Address adres, IEnumerable<Product> urunler, DateTime tarih, int gunOnce, Random rnd, int sira)
    {
        var durum = gunOnce switch
        {
            0 => OrderStatus.Beklemede,
            1 => OrderStatus.Onaylandi,
            2 => OrderStatus.Hazirlaniyor,
            <= 5 => OrderStatus.Kargolandi,
            _ => rnd.Next(100) < 7 ? OrderStatus.Iptal : OrderStatus.TeslimEdildi
        };
        var o = new Order
        {
            SiparisNo = $"SP{tarih:yyMMddHHmm}{sira:000}",
            UserId = musteri.Id,
            TeslimatAdSoyad = adres.AdSoyad,
            TeslimatTelefon = adres.Telefon,
            TeslimatAdresi = adres.TekSatir,
            Tarih = tarih,
            Durum = durum
        };
        foreach (var u in urunler)
            o.Items.Add(new OrderItem { ProductId = u.Id, UrunAdi = u.Ad, Adet = rnd.Next(100) < 85 ? 1 : 2, BirimFiyat = u.Fiyat });

        o.AraToplam = o.Items.Sum(i => i.Adet * i.BirimFiyat);
        o.Kargo = o.AraToplam >= Sabitler.UcretsizKargoLimiti ? 0 : Sabitler.KargoUcreti;
        o.Toplam = o.AraToplam + o.Kargo;
        if (durum is OrderStatus.Kargolandi or OrderStatus.TeslimEdildi) o.KargoTakipNo = $"KRG{rnd.Next(10000000, 99999999)}";
        o.Payment = new Payment { Tutar = o.Toplam, Basarili = true, KartSon4 = rnd.Next(1000, 9999).ToString(), Tarih = tarih };

        // Durum geçmişi
        var yol = new List<OrderStatus> { OrderStatus.Beklemede };
        if (durum == OrderStatus.Iptal) yol.Add(OrderStatus.Iptal);
        else
            foreach (var s in new[] { OrderStatus.Onaylandi, OrderStatus.Hazirlaniyor, OrderStatus.Kargolandi, OrderStatus.TeslimEdildi })
                if (s <= durum) yol.Add(s);
        OrderStatus? onceki = null;
        for (int i = 0; i < yol.Count; i++)
        {
            o.StatusHistory.Add(new OrderStatusHistory
            {
                EskiDurum = onceki,
                YeniDurum = yol[i],
                IslemYapan = i == 0 ? "Müşteri" : "Depo Sorumlusu",
                Tarih = Min(tarih.AddHours(i * 18), DateTime.Now.AddMinutes(-(yol.Count - i))),
                Not = i == 0 ? "Sipariş oluşturuldu" : null
            });
            onceki = yol[i];
        }
        return o;
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}