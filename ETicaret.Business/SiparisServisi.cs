using ETicaret.DataAccess.Interfaces;
using ETicaret.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Business;

public class CheckoutRequest
{
    public int AddressId { get; set; }
    public string? KuponKodu { get; set; }
    public string KartSahibi { get; set; } = "";
    public string KartNo { get; set; } = "";
    public string SonKullanma { get; set; } = "";
    public string Cvv { get; set; } = "";
}

public class OrderFilter
{
    public OrderStatus? Durum { get; set; }
    public DateTime? Baslangic { get; set; }
    public DateTime? Bitis { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
}

public interface IOrderService
{
    Task<Result<Order>> PlaceOrderAsync(string userId, CheckoutRequest req);
    Task<List<Order>> GetMyOrdersAsync(string userId);
    Task<Order?> GetDetailAsync(int id, string? userId = null);
    Task<PagedResult<Order>> SearchAsync(OrderFilter f);
    Task<Result> UpdateStatusAsync(int orderId, OrderStatus yeni, string? kargoTakipNo, string? not, string islemYapan);
    Task<Result> CancelByCustomerAsync(string userId, int orderId);
    Task<Result> RequestReturnAsync(string userId, int orderId, string? sebep);
    IReadOnlyList<OrderStatus> AllowedNext(OrderStatus mevcut);
}

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _uow;
    private readonly ICartService _cart;
    private readonly IEmailService _email;
    private readonly IAuditService _audit;

    /// <summary>FR-24: Sipariş durum geçişleri</summary>
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Gecisler = new()
    {
        [OrderStatus.Beklemede] = new[] { OrderStatus.Onaylandi, OrderStatus.Iptal },
        [OrderStatus.Onaylandi] = new[] { OrderStatus.Hazirlaniyor, OrderStatus.Iptal },
        [OrderStatus.Hazirlaniyor] = new[] { OrderStatus.Kargolandi, OrderStatus.Iptal },
        [OrderStatus.Kargolandi] = new[] { OrderStatus.TeslimEdildi },
        [OrderStatus.TeslimEdildi] = new[] { OrderStatus.IadeTalebi },
        [OrderStatus.IadeTalebi] = new[] { OrderStatus.IadeEdildi, OrderStatus.TeslimEdildi },
        [OrderStatus.Iptal] = Array.Empty<OrderStatus>(),
        [OrderStatus.IadeEdildi] = Array.Empty<OrderStatus>()
    };

    public OrderService(IUnitOfWork uow, ICartService cart, IEmailService email, IAuditService audit)
    {
        _uow = uow;
        _cart = cart;
        _email = email;
        _audit = audit;
    }

    public IReadOnlyList<OrderStatus> AllowedNext(OrderStatus mevcut) => Gecisler[mevcut];

    /// <summary>
    /// FR-19..23 + NFR-11/12: Sipariş oluşturma. Stok düşme, sipariş kaydı, ödeme, kupon kullanımı ve
    /// sepet boşaltma TEK transaction içinde yapılır; herhangi biri başarısız olursa hepsi geri alınır.
    /// </summary>
    public async Task<Result<Order>> PlaceOrderAsync(string userId, CheckoutRequest req)
    {
        var sepet = await _cart.GetSummaryAsync(userId, req.KuponKodu);
        if (sepet.Bos) return Result<Order>.Fail("Sepetiniz boş.");
        if (!string.IsNullOrWhiteSpace(req.KuponKodu) && !sepet.Kupon.Gecerli)
            return Result<Order>.Fail(sepet.Kupon.Mesaj);

        var adres = await _uow.Addresses.Query().AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == req.AddressId && a.UserId == userId);
        if (adres == null) return Result<Order>.Fail("Lütfen bir teslimat adresi seçin.");

        // FR-20: Ödeme simülasyonu
        var odeme = OdemeSimulasyonu(req);
        if (!odeme.Ok) return Result<Order>.Fail(odeme.Mesaj);

        Order created;
        await using var tx = await _uow.BeginTransactionAsync();
        try
        {
            var order = new Order
            {
                SiparisNo = $"SP{DateTime.Now:yyMMddHHmmss}{Random.Shared.Next(100, 999)}",
                UserId = userId,
                TeslimatAdSoyad = adres.AdSoyad,
                TeslimatTelefon = adres.Telefon,
                TeslimatAdresi = adres.TekSatir,
                AraToplam = sepet.AraToplam,
                Indirim = sepet.Indirim,
                Kargo = sepet.Kargo,
                Toplam = sepet.Toplam,
                CouponId = sepet.Kupon.Coupon?.Id,
                Durum = OrderStatus.Beklemede
            };

            foreach (var item in sepet.Items)
            {
                // NFR-12: atomik stok düşme
                if (!await _uow.Products.TryDecreaseStockAsync(item.ProductId, item.Adet))
                {
                    await tx.RollbackAsync();
                    return Result<Order>.Fail($"'{item.Product!.Ad}' için yeterli stok kalmadı. Lütfen sepetinizi güncelleyin.");
                }
                // FR-22: sipariş anındaki fiyat saklanır
                order.Items.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    UrunAdi = item.Product!.Ad,
                    Adet = item.Adet,
                    BirimFiyat = item.Product.Fiyat
                });
            }

            order.StatusHistory.Add(new OrderStatusHistory
            { YeniDurum = OrderStatus.Beklemede, Not = "Sipariş oluşturuldu", IslemYapan = "Müşteri" });
            order.Payment = new Payment
            {
                Tutar = order.Toplam,
                Basarili = true,
                KartSon4 = req.KartNo.Replace(" ", "")[^4..]
            };
            await _uow.Orders.AddAsync(order);
            await _uow.SaveAsync();

            foreach (var i in order.Items)
                await _uow.StockMovements.AddAsync(new StockMovement
                { ProductId = i.ProductId, Tur = StockMovementType.Satis, Miktar = -i.Adet, Aciklama = $"Sipariş {order.SiparisNo}", IslemYapanId = userId });

            if (sepet.Kupon.Coupon != null)
            {
                var kupon = await _uow.Coupons.GetByIdAsync(sepet.Kupon.Coupon.Id);
                if (kupon == null || kupon.KullanimSayisi >= kupon.KullanimLimiti)
                {
                    await tx.RollbackAsync();
                    return Result<Order>.Fail("Kuponun kullanım limiti doldu.");
                }
                kupon.KullanimSayisi++;
            }

            // Sepeti boşalt
            var cartItems = await _uow.CartItems.Query().Where(c => c.UserId == userId).ToListAsync();
            foreach (var c in cartItems) _uow.CartItems.Remove(c);

            await _uow.SaveAsync();
            await tx.CommitAsync();
            created = order;
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            throw;
        }

        // FR-23: onay e-postası (transaction dışında)
        await SendOrderMailAsync(created.Id, "Siparişiniz alındı",
            $"<p>{created.SiparisNo} numaralı siparişiniz alındı. Toplam: <b>{created.Toplam:N2} TL</b></p>");
        return Result<Order>.Success(created, "Siparişiniz başarıyla oluşturuldu.");
    }

    /// <summary>
    /// Gerçek ödeme altyapısı kapsam dışıdır. Kart numarası 16 haneli ve Luhn kontrolünden geçerse ödeme başarılı sayılır.
    /// Demo için "4000 0000 0000 0002" kartı her zaman reddedilir.
    /// </summary>
    private static Result OdemeSimulasyonu(CheckoutRequest r)
    {
        var no = new string((r.KartNo ?? "").Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(r.KartSahibi)) return Result.Fail("Kart sahibinin adını girin.");
        if (no.Length != 16 || !Luhn(no)) return Result.Fail("Kart numarası geçersiz.");
        if (no == "4000000000000002") return Result.Fail("Ödeme bankanız tarafından reddedildi (simülasyon).");
        if (string.IsNullOrWhiteSpace(r.Cvv) || r.Cvv.Length != 3 || !r.Cvv.All(char.IsDigit)) return Result.Fail("CVV 3 haneli olmalıdır.");
        var parts = (r.SonKullanma ?? "").Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var ay) || !int.TryParse(parts[1], out var yil) || ay is < 1 or > 12)
            return Result.Fail("Son kullanma tarihini AA/YY biçiminde girin.");
        var sonGun = new DateTime(2000 + yil, ay, 1).AddMonths(1);
        if (sonGun <= DateTime.Today) return Result.Fail("Kartın son kullanma tarihi geçmiş.");
        return Result.Success();
    }

    private static bool Luhn(string digits)
    {
        int sum = 0; bool alt = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int n = digits[i] - '0';
            if (alt) { n *= 2; if (n > 9) n -= 9; }
            sum += n; alt = !alt;
        }
        return sum % 10 == 0;
    }

    public Task<List<Order>> GetMyOrdersAsync(string userId) => _uow.Orders.GetByUserAsync(userId);

    public Task<Order?> GetDetailAsync(int id, string? userId = null) => _uow.Orders.GetDetailAsync(id, userId);

    public async Task<PagedResult<Order>> SearchAsync(OrderFilter f)
    {
        var q = _uow.Orders.Query().Include(o => o.User).AsNoTracking();
        if (f.Durum.HasValue) q = q.Where(o => o.Durum == f.Durum);
        if (f.Baslangic.HasValue) q = q.Where(o => o.Tarih >= f.Baslangic.Value.Date);
        if (f.Bitis.HasValue) q = q.Where(o => o.Tarih < f.Bitis.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var t = f.Q.Trim().ToLower();
            q = q.Where(o => o.SiparisNo.ToLower().Contains(t) || o.User!.Email!.ToLower().Contains(t)
                          || (o.User.Ad + " " + o.User.Soyad).ToLower().Contains(t));
        }
        var page = Math.Max(f.Page, 1);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(o => o.Tarih).Skip((page - 1) * Sabitler.SayfaBoyutu).Take(Sabitler.SayfaBoyutu).ToListAsync();
        return new PagedResult<Order> { Items = items, Page = page, PageSize = Sabitler.SayfaBoyutu, TotalCount = total };
    }

    /// <summary>FR-26/28/29/30: Durum güncelleme; iptal ve iadede stok geri eklenir.</summary>
    public async Task<Result> UpdateStatusAsync(int orderId, OrderStatus yeni, string? kargoTakipNo, string? not, string islemYapan)
    {
        var order = await _uow.Orders.Query().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return Result.Fail("Sipariş bulunamadı.");
        var eski = order.Durum;
        if (!Gecisler[eski].Contains(yeni))
            return Result.Fail($"'{eski.ToText()}' durumundaki sipariş '{yeni.ToText()}' yapılamaz.");
        if (yeni == OrderStatus.Kargolandi && string.IsNullOrWhiteSpace(kargoTakipNo))
            return Result.Fail("Kargoya verirken takip numarası girilmelidir.");

        await using var tx = await _uow.BeginTransactionAsync();
        if (yeni is OrderStatus.Iptal or OrderStatus.IadeEdildi)
        {
            var tur = yeni == OrderStatus.Iptal ? StockMovementType.Iptal : StockMovementType.Iade;
            foreach (var i in order.Items)
            {
                await _uow.Products.IncreaseStockAsync(i.ProductId, i.Adet);
                await _uow.StockMovements.AddAsync(new StockMovement
                { ProductId = i.ProductId, Tur = tur, Miktar = i.Adet, Aciklama = $"Sipariş {order.SiparisNo} - {yeni.ToText()}" });
            }
        }

        order.Durum = yeni;
        if (yeni == OrderStatus.Kargolandi) order.KargoTakipNo = kargoTakipNo!.Trim();
        await _uow.OrderStatusHistories.AddAsync(new OrderStatusHistory
        { OrderId = order.Id, EskiDurum = eski, YeniDurum = yeni, Not = not, IslemYapan = islemYapan });
        await _uow.SaveAsync();
        await tx.CommitAsync();

        await _audit.LogAsync("Sipariş durumu", "Orders", order.SiparisNo, eski.ToText(), yeni.ToText());
        var ek = yeni == OrderStatus.Kargolandi ? $"<p>Kargo takip no: <b>{order.KargoTakipNo}</b></p>" : "";
        await SendOrderMailAsync(order.Id, $"Sipariş durumu: {yeni.ToText()}",
            $"<p>{order.SiparisNo} numaralı siparişinizin durumu <b>{yeni.ToText()}</b> olarak güncellendi.</p>{ek}");
        return Result.Success($"Sipariş durumu '{yeni.ToText()}' olarak güncellendi.");
    }

    public async Task<Result> CancelByCustomerAsync(string userId, int orderId)
    {
        var o = await _uow.Orders.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId);
        if (o == null) return Result.Fail("Sipariş bulunamadı.");
        if (!o.IptalEdilebilir) return Result.Fail("Kargoya verilmiş sipariş iptal edilemez.");
        return await UpdateStatusAsync(orderId, OrderStatus.Iptal, null, "Müşteri iptal etti", "Müşteri");
    }

    public async Task<Result> RequestReturnAsync(string userId, int orderId, string? sebep)
    {
        var o = await _uow.Orders.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId);
        if (o == null) return Result.Fail("Sipariş bulunamadı.");
        if (o.Durum != OrderStatus.TeslimEdildi) return Result.Fail("Yalnızca teslim edilen siparişler için iade talebi oluşturulabilir.");
        return await UpdateStatusAsync(orderId, OrderStatus.IadeTalebi, null, sebep ?? "İade talebi", "Müşteri");
    }

    private async Task SendOrderMailAsync(int orderId, string konu, string body)
    {
        var email = await _uow.Orders.Query().Where(o => o.Id == orderId).Select(o => o.User!.Email).FirstOrDefaultAsync();
        if (!string.IsNullOrEmpty(email)) await _email.SendAsync(email, konu, body);
    }
}
