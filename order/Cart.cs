using System.Globalization;

namespace Order;

// Все денежные значения в модуле хранятся в копейках.
public sealed record Item(string Name, long Price, int Quantity);
public sealed record Result(long Amount, long Discount, long Delivery, long Final);

public sealed class Cart
{
    private readonly List<Item> items = new();
    public IReadOnlyList<Item> Items { get; }
    public bool Promo { get; private set; }
    public Result Summary { get; private set; } = new(0, 0, 0, 0);

    public Cart() => Items = items.AsReadOnly();

    public void Add(string name, long price, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateChange(0, price, quantity);
        items.Add(new Item(name.Trim(), price, quantity));
        Recalculate();
    }

    public void Change(int index, int quantity)
    {
        Item old = items[index];
        ValidateChange(Calculator.Position(old.Price, old.Quantity), old.Price, quantity);
        items[index] = old with { Quantity = quantity };
        Recalculate();
    }

    public void Remove(int index)
    {
        items.RemoveAt(index);
        Recalculate();
    }

    // Пустая строка снимает промокод. Опечатка сохраняет прошлое состояние.
    public bool ApplyPromo(string code)
    {
        code = code.Trim();
        if (code.Length > 0 && !code.Equals("SALE200", StringComparison.OrdinalIgnoreCase))
            return false;
        Promo = code.Length > 0;
        Recalculate();
        return true;
    }

    private void ValidateChange(long oldValue, long price, int quantity)
    {
        // Проверяем новую сумму до изменения корзины.
        _ = checked(Summary.Amount - oldValue + Calculator.Position(price, quantity));
    }

    private void Recalculate() => Summary = Calculator.Total(items, Promo);
}

public static class Calculator
{
    public static long Position(long price, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        return checked(price * quantity);
    }

    public static long Discount(long amount, bool promo)
    {
        long percent = amount >= 300_000 ? amount / 10 : 0;
        long fixedDiscount = promo ? 20_000 : 0;
        return Math.Min(amount, Math.Max(percent, fixedDiscount));
    }

    public static long Delivery(long amount) => amount > 0 ? 15_000 : 0;

    public static Result Total(IEnumerable<Item> items, bool promo)
    {
        long amount = items.Sum(i => Position(i.Price, i.Quantity));
        long discount = Discount(amount, promo);
        long delivery = Delivery(amount);
        return new Result(amount, discount, delivery, checked(amount - discount + delivery));
    }
}

public static class Money
{
    public static long Parse(string value)
    {
        string text = value.Trim().Replace(',', '.');
        int dot = text.IndexOf('.');
        if (text.Length == 0 || dot == 0 || dot == text.Length - 1 ||
            (dot >= 0 && text.Length - dot > 3) ||
            !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var rubles))
            throw new FormatException("Введите цену с точностью до копейки.");
        return checked((long)(rubles * 100));
    }

    public static string Format(long value) =>
        (value / 100m).ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',');
}
