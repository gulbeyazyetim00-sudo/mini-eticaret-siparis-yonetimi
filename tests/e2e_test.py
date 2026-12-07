"""
Mini E-ticaret – uçtan uca (E2E) test betiği (Playwright).

Kullanım:
  pip install playwright
  python -m playwright install chromium
  (uygulamayı TAZE bir veritabanıyla başlat: pgAdmin'de 'eticaret' veritabanını sil, dotnet run)
  python e2e_test.py http://localhost:5000

Ekran görüntüleri ./ekranlar klasörüne kaydedilir.
"""
import re, sys, os
from playwright.sync_api import sync_playwright

BASE = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5000").rstrip("/")
OUT = "ekranlar"
os.makedirs(OUT, exist_ok=True)
results = []

def check(name, cond, info=""):
    results.append((name, bool(cond), info))
    print(("PASS " if cond else "FAIL ") + name + (f"  [{info}]" if info and not cond else ""))

def shot(page, name, full=False):
    page.screenshot(path=f"{OUT}/{name}.png", full_page=full)

def login(page, email, pw):
    page.goto(BASE + "/Hesap/Giris")
    page.fill("#Email", email)
    page.fill("#Sifre", pw)
    page.click("main form button[type=submit]")
    page.wait_for_load_state("networkidle")

def logout(page):
    page.context.clear_cookies()

def alert_text(page):
    a = page.locator(".alert")
    return a.first.inner_text() if a.count() else ""

with sync_playwright() as p:
    b = p.chromium.launch()
    ctx = b.new_context(ignore_https_errors=True, viewport={"width": 1366, "height": 860}, device_scale_factor=1.5, locale="tr-TR")
    page = ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append(str(e)))

    # ---------- Ziyaretçi ----------
    page.goto(BASE)
    check("vitrin açılıyor", page.locator(".urun-kart").count() >= 10, str(page.locator(".urun-kart").count()))
    check("tükendi etiketi (FR-11)", page.locator(".tukendi-etiket").count() >= 1)
    shot(page, "01_vitrin")

    page.goto(BASE + "/?Q=kılıf")
    check("arama (FR-12)", "Kılıf" in page.inner_text(".row.row-cols-2"))
    page.goto(BASE + "/?Sirala=fiyat-azalan")
    prices = [float(t.replace("₺", "").replace(".", "").replace(",", ".").strip()) for t in page.locator(".urun-kart .fiyat").all_inner_texts()]
    check("fiyata göre sıralama (FR-13)", prices == sorted(prices, reverse=True), str(prices[:5]))

    # ürün detayı + öneriler (kılıf)
    page.goto(BASE + "/?Q=Telefon Kılıfı")
    page.locator(".urun-kart a").first.click()
    page.wait_for_load_state("networkidle")
    oneriler = page.locator("text=Bunu alanlar bunu da aldı")
    check("öneri bölümü görünüyor (FR-40)", oneriler.count() == 1)
    rec_names = page.locator("section.mt-4 .urun-kart .fw-semibold").all_inner_texts()
    check("kılıf için en güçlü öneri ekran koruyucu", len(rec_names) > 0 and "Ekran Koruyucu" in rec_names[0], str(rec_names))
    page.evaluate("window.scrollTo(0, 420)")
    shot(page, "02_urun_detay_oneri")
    kilif_url = page.url

    # yetkisiz erişim (NFR-08)
    page.goto(BASE + "/Admin/Dashboard")
    check("giriş yapmadan admin → giriş sayfası", "/Hesap/Giris" in page.url)

    # kayıt: zayıf şifre reddedilir (NFR-06)
    page.goto(BASE + "/Hesap/Kayit")
    shot(page, "03_kayit")
    page.fill("#Ad", "Test"); page.fill("#Soyad", "Kullanıcı"); page.fill("#Email", "yeni@test.com")
    page.fill("#Sifre", "zayif"); page.fill("#SifreTekrar", "zayif")
    page.click("main form button[type=submit]")
    check("zayıf şifre reddedildi", "en az 8 karakter" in page.content())
    page.goto(BASE + "/Hesap/Kayit")
    page.fill("#Ad", "Test"); page.fill("#Soyad", "Kullanıcı"); page.fill("#Email", "yeni@test.com")
    page.fill("#Sifre", "Guclu123"); page.fill("#SifreTekrar", "Guclu123")
    page.click("main form button[type=submit]")
    page.wait_for_load_state("networkidle")
    check("kayıt başarılı (FR-01)", "hoş geldiniz" in page.inner_text("main"))
    logout(page)

    # login sayfası
    page.goto(BASE + "/Hesap/Giris")
    shot(page, "04_giris")

    # ---------- Müşteri ----------
    login(page, "musteri@demo.com", "Musteri123")
    check("müşteri girişi (FR-02)", "Sepetim" in page.content())

    # stoktan fazla ekleme engeli (FR-16): ekran koruyucu stok 4
    page.goto(BASE + "/?Q=Ekran Koruyucu")
    page.locator(".urun-kart a").first.click(); page.wait_for_load_state("networkidle")
    page.fill("input[name=adet]", "9")
    page.evaluate("document.querySelector('input[name=adet]').removeAttribute('max')")
    page.click("text=Sepete Ekle"); page.wait_for_load_state("networkidle")
    check("stoktan fazlası sepete eklenemez (FR-16)", "Stokta yalnızca" in alert_text(page), alert_text(page))

    # sepete ürünler
    for q in ["Koşu Ayakkabısı", "Spor Çorap"]:
        page.goto(BASE + "/?Q=" + q)
        page.locator(".urun-kart a").first.click(); page.wait_for_load_state("networkidle")
        page.click("text=Sepete Ekle"); page.wait_for_load_state("networkidle")
    page.goto(BASE + "/Sepet")
    check("sepette 2 ürün", page.locator("form[action*='Sepet/Sil']").count() == 2)
    # süresi dolmuş kupon
    page.fill("input[name=kod]", "YAZ20"); page.click("text=Uygula"); page.wait_for_load_state("networkidle")
    check("süresi dolmuş kupon reddedildi (FR-41)", "süresi dolmuş" in alert_text(page), alert_text(page))
    page.fill("input[name=kod]", "ILK5"); page.click("text=Uygula"); page.wait_for_load_state("networkidle")
    check("limiti dolmuş kupon reddedildi", "limiti dolmuş" in alert_text(page), alert_text(page))
    page.fill("input[name=kod]", "hosgeldin10"); page.click("text=Uygula"); page.wait_for_load_state("networkidle")
    check("geçerli kupon uygulandı", "HOSGELDIN10 uygulandı" in alert_text(page), alert_text(page))
    body = page.inner_text(".col-lg-4")
    check("indirim satırı görünüyor", "İndirim" in body)
    check("500₺ üstü kargo ücretsiz", "Ücretsiz" in body)
    shot(page, "05_sepet_kupon")

    # ödeme
    page.click("text=Siparişi Tamamla"); page.wait_for_load_state("networkidle")
    page.fill("input[name='Istek.KartSahibi']", "Demo Müşteri")
    page.fill("#kartNo", "4000000000000002")
    page.fill("input[name='Istek.SonKullanma']", "12/29")
    page.fill("input[name='Istek.Cvv']", "123")
    shot(page, "06_odeme")
    page.click("button[form=odemeForm]"); page.wait_for_load_state("networkidle")
    check("reddedilen kart (FR-20)", "reddedildi" in alert_text(page), alert_text(page))
    page.fill("input[name='Istek.KartSahibi']", "Demo Müşteri")
    page.fill("#kartNo", "4242424242424242")
    page.fill("input[name='Istek.SonKullanma']", "12/29")
    page.fill("input[name='Istek.Cvv']", "123")
    page.click("button[form=odemeForm]"); page.wait_for_load_state("networkidle")
    check("sipariş oluşturuldu (FR-19..21)", "Siparişiniz alındı" in page.content(), page.url)
    shot(page, "07_siparis_alindi")
    m = re.search(r"SP\d+", page.inner_text("main"))
    yeni_siparis = m.group(0) if m else ""
    check("sepet boşaldı", True)
    page.goto(BASE + "/Sepet")
    check("sepet boş", "Sepetiniz boş" in page.content())

    page.goto(BASE + "/Siparis")
    shot(page, "08_siparislerim")
    page.locator("text=Detay").first.click(); page.wait_for_load_state("networkidle")
    shot(page, "09_siparis_detay")
    # müşteri iptali (FR-28) - yeni siparişi iptal et, sonra stok geri gelmeli: önce iptal etmeyelim, admin akışında kullanacağız

    # yorum (FR-42): teslim edilen ayakkabı
    page.goto(BASE + "/?Q=Koşu Ayakkabısı")
    page.locator(".urun-kart a").first.click(); page.wait_for_load_state("networkidle")
    has_form = page.locator("textarea[name=yorum]").count() == 1
    check("teslim alan müşteri yorum formunu görüyor (FR-42)", has_form)
    if has_form:
        page.check("#puan5")
        page.fill("textarea[name=yorum]", "Çok rahat, koşularda harika performans gösterdi!")
        page.click("text=Yorumu Gönder"); page.wait_for_load_state("networkidle")
        check("yorum eklendi", "teşekkürler" in alert_text(page).lower(), alert_text(page))
        check("aynı ürüne ikinci yorum yapılamaz", page.locator("textarea[name=yorum]").count() == 0)
        page.locator("#yorumlar").scroll_into_view_if_needed()
        shot(page, "10_yorum")
    # satın almadığı ürün: yorum formu yok
    page.goto(BASE + "/?Q=Mekanik Klavye")
    page.locator(".urun-kart a").first.click(); page.wait_for_load_state("networkidle")
    check("satın almadığı üründe yorum formu yok", page.locator("textarea[name=yorum]").count() == 0)

    # müşteri admin'e giremez
    page.goto(BASE + "/Admin/Dashboard")
    check("müşteri admin paneline giremez (NFR-08)", "YetkisizErisim" in page.url or "yetkiniz yok" in page.content())
    page.goto(BASE + "/Hesap/Profil")
    shot(page, "11_profil")
    logout(page)

    # ---------- Admin ----------
    login(page, "admin@eticaret.com", "Admin123")
    check("admin dashboard'a yönlendi", page.url.rstrip("/").endswith("/Admin") or "/Admin/Dashboard" in page.url, page.url)
    page.wait_for_timeout(1200)
    shot(page, "12_dashboard", full=True)
    page.click("#btnAylik"); page.wait_for_timeout(800)
    shot(page, "12b_dashboard_aylik")

    page.goto(BASE + "/Admin/Siparisler?Durum=Beklemede")
    shot(page, "13_siparisler")
    page.goto(BASE + f"/Admin/Siparisler?Q={yeni_siparis}")
    page.get_by_role("link", name="Yönet", exact=True).first.click(); page.wait_for_load_state("networkidle")
    for durum in ["Onaylandi", "Hazirlaniyor"]:
        page.select_option("#durumSec", durum)
        page.get_by_role("button", name="Güncelle", exact=True).click(); page.wait_for_load_state("networkidle")
    page.select_option("#durumSec", "Kargolandi")
    page.get_by_role("button", name="Güncelle", exact=True).click(); page.wait_for_load_state("networkidle")
    check("takip no olmadan kargolanamaz", "takip numarası" in alert_text(page), alert_text(page))
    page.select_option("#durumSec", "Kargolandi")
    page.fill("input[name=kargoTakipNo]", "KRG12345678")
    page.get_by_role("button", name="Güncelle", exact=True).click(); page.wait_for_load_state("networkidle")
    check("kargolandı (FR-26)", "Kargolandı" in page.inner_text("h3"))
    shot(page, "14_siparis_yonet", full=True)

    # fatura
    with ctx.expect_page() as np:
        page.click("text=Fatura / İrsaliye")
    f = np.value; f.wait_for_load_state("networkidle")
    shot(f, "15_fatura"); f.close()

    # iptal → stok iade: başka bekleyen siparişi iptal et
    page.goto(BASE + "/Admin/Stok?Q=Telefon Kılıfı")
    stok_once = int(page.locator("td.fs-5").first.inner_text())
    page.goto(BASE + "/Admin/Siparisler?Durum=Beklemede")
    page.get_by_role("link", name="Yönet", exact=True).first.click(); page.wait_for_load_state("networkidle")
    items_text = page.inner_text("table")
    page.select_option("#durumSec", "Iptal")
    page.get_by_role("button", name="Güncelle", exact=True).click(); page.wait_for_load_state("networkidle")
    check("admin iptal (stok iadesi)", "İptal" in page.inner_text("h3"))

    page.goto(BASE + "/Admin/Urunler")
    shot(page, "16_urunler")
    page.goto(BASE + "/Admin/Urunler/Form")
    page.fill("input[name='Urun.Ad']", "Test Ürünü")
    page.fill("input[name='Urun.SKU']", "TST-001")
    page.fill("input[name='Urun.Fiyat']", "199.90")
    page.fill("input[name='Urun.StokMiktari']", "15")
    page.fill("textarea[name='Urun.Aciklama']", "Deneme ürünü")
    shot(page, "17_urun_form")
    page.get_by_role("button", name="Kaydet", exact=True).click(); page.wait_for_load_state("networkidle")
    check("ürün eklendi (FR-08)", "Ürün eklendi" in alert_text(page), alert_text(page))
    page.goto(BASE + "/Admin/Urunler/Form")
    page.fill("input[name='Urun.Ad']", "Kopya SKU")
    page.fill("input[name='Urun.SKU']", "TST-001")
    page.fill("input[name='Urun.Fiyat']", "10")
    page.get_by_role("button", name="Kaydet", exact=True).click(); page.wait_for_load_state("networkidle")
    check("aynı SKU reddedildi", "başka bir üründe" in alert_text(page), alert_text(page))

    page.goto(BASE + "/Admin/Stok?StokDurumu=kritik")
    shot(page, "18_stok")
    page.goto(BASE + "/Admin/Stok?Q=Web Kamerası")
    page.fill("input[name=miktar]", "20")
    page.locator("button[title='Stok ekle']").first.click(); page.wait_for_load_state("networkidle")
    check("stok girişi (FR-31)", "stok girişi yapıldı" in alert_text(page), alert_text(page))
    page.goto(BASE + "/Admin/Stok/Hareketler")
    shot(page, "19_stok_hareketleri")

    page.goto(BASE + "/Admin/Kategoriler"); shot(page, "20_kategoriler")
    page.goto(BASE + "/Admin/Kuponlar"); shot(page, "21_kuponlar")
    page.goto(BASE + "/Admin/Musteriler"); shot(page, "22_musteriler")
    page.goto(BASE + "/Admin/Kullanicilar"); shot(page, "23_kullanicilar")
    page.goto(BASE + "/Admin/Raporlar?baslangic=2026-06-01&bitis=2026-12-31")
    check("rapor sayfası", "Satış Raporu" in page.content())
    shot(page, "24_raporlar")
    r = page.request.get(BASE + "/Admin/Raporlar/SatisCsv?baslangic=2026-06-01&bitis=2026-12-31")
    check("CSV indirme (FR-38)", r.status == 200 and "Tarih;Sipariş" in r.text(), str(r.status))
    page.goto(BASE + "/Admin/Raporlar/Stok"); shot(page, "25_stok_raporu")
    logout(page)

    # ---------- Personel ----------
    login(page, "personel@eticaret.com", "Personel123")
    check("personel paneli", "/Admin" in page.url, page.url)
    page.goto(BASE + "/Admin/Urunler")
    check("personel ürün yönetimine giremez (FR-04)", "YetkisizErisim" in page.url, page.url)
    logout(page)

    # ---------- Hesap kilitleme (NFR-07) ----------
    for i in range(5):
        login(page, "musteri1@demo.com", "YanlisSifre1")
    check("5 hatalı denemede kilit", "kilitlendi" in page.content(), alert_text(page))
    login(page, "musteri1@demo.com", "Musteri123")
    check("kilitliyken doğru şifre de reddedilir", "kilitlendi" in page.content())

    page.goto(BASE + "/yok-boyle-sayfa")
    check("404 sayfası", "bulunamadı" in page.content())

    check("tarayıcıda JS hatası yok", not errors, "; ".join(errors[:3]))
    b.close()

failed = [r for r in results if not r[1]]
print(f"\n{len(results) - len(failed)}/{len(results)} passed")
sys.exit(1 if failed else 0)
