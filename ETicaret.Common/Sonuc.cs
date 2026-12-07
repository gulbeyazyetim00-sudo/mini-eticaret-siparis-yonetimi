namespace ETicaret.Common;

/// <summary>İş katmanı işlemlerinin sonucu</summary>
public class Result
{
    public bool Ok { get; init; }
    public string Mesaj { get; init; } = "";
    public static Result Success(string mesaj = "İşlem başarılı.") => new() { Ok = true, Mesaj = mesaj };
    public static Result Fail(string mesaj) => new() { Ok = false, Mesaj = mesaj };
}

public class Result<T> : Result
{
    public T? Data { get; init; }
    public static Result<T> Success(T data, string mesaj = "İşlem başarılı.") => new() { Ok = true, Data = data, Mesaj = mesaj };
    public static new Result<T> Fail(string mesaj) => new() { Ok = false, Mesaj = mesaj };
}

/// <summary>NFR-03: Listeler sayfalı getirilir</summary>
public class PagedResult<T>
{
    public List<T> Items { get; init; } = new();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)Math.Max(PageSize, 1));
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public static class Sabitler
{
    public const int SayfaBoyutu = 20;
    public const decimal UcretsizKargoLimiti = 500m;
    public const decimal KargoUcreti = 49.90m;
}
