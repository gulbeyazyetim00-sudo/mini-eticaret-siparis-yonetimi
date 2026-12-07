using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ETicaret.Web.Infrastructure;

/// <summary>
/// Uygulama tr-TR kültüründe çalışır (1.234,56). Ancak HTML &lt;input type="number"&gt; değeri her zaman
/// noktalı gönderir (199.90). Bu binder iki biçimi de doğru okur; aksi halde 199.90 → 19990 olurdu.
/// </summary>
public class EsnekDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext ctx)
    {
        var value = ctx.ValueProvider.GetValue(ctx.ModelName);
        if (value == ValueProviderResult.None) return Task.CompletedTask;
        ctx.ModelState.SetModelValue(ctx.ModelName, value);

        var s = value.FirstValue?.Trim();
        if (string.IsNullOrEmpty(s))
        {
            if (Nullable.GetUnderlyingType(ctx.ModelType) != null) ctx.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        // Yalnızca nokta varsa (input type=number) → ondalık ayraç noktadır
        var culture = s.Contains('.') && !s.Contains(',') ? CultureInfo.InvariantCulture : new CultureInfo("tr-TR");
        if (decimal.TryParse(s, NumberStyles.Number, culture, out var d))
            ctx.Result = ModelBindingResult.Success(d);
        else
            ctx.ModelState.TryAddModelError(ctx.ModelName, "Geçerli bir sayı girin.");
        return Task.CompletedTask;
    }
}

public class EsnekDecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(decimal) || context.Metadata.ModelType == typeof(decimal?)
            ? new EsnekDecimalModelBinder()
            : null;
}
