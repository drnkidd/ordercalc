using Order;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
int count = 0, errors = 0;
void Check<T>(string name, T expected, T actual)
{
    count++;
    bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
    Console.WriteLine($"{(ok ? "OK" : "ОШИБКА")}  {name}");
    if (!ok)
    {
        Console.WriteLine($"Ожидалось {expected}, получено {actual}");
        errors++;
    }
}

void Reject<T>(string name, Action action) where T : Exception
{
    try { action(); }
    catch (T) { Check(name, true, true); return; }
    Check(name, true, false);
}

void Step(string label, Result expected, Result actual)
{
    Check(label, expected, actual);
    Console.WriteLine($"    {Money.Format(actual.Amount)} - {Money.Format(actual.Discount)} + " +
                      $"{Money.Format(actual.Delivery)} = {Money.Format(actual.Final)} руб.");
}

void Scenario()
{
    var cart = new Cart();
    cart.Add("Наушники", 150_000, 1);
    Step("Первая позиция", new(150000, 0, 15000, 165000), cart.Summary);
    cart.Add("Колонка", 150_000, 1);
    Step("Вторая позиция", new(300000, 30000, 15000, 285000), cart.Summary);
    cart.ApplyPromo("SALE200");
    Step("Две акции", new(300000, 30000, 15000, 285000), cart.Summary);
    cart.Remove(1);
    Step("Удаление второй позиции", new(150000, 20000, 15000, 145000), cart.Summary);
    cart.Change(0, 2);
    Step("Две единицы одного товара", new(300000, 30000, 15000, 285000), cart.Summary);
    cart.Remove(0);
    Step("Пустая корзина", new(0, 0, 0, 0), cart.Summary);
}

Result Single(long price, bool promo = false) => Calculator.Total([new Item("Товар", price, 1)], promo);

if (!args.Contains("--scenario"))
{
    Step("2999 без промокода", new(299900, 0, 15000, 314900), Single(299900));
    Step("3000 без промокода", new(300000, 30000, 15000, 285000), Single(300000));
    Step("На копейку ниже порога", new(299999, 0, 15000, 314999), Single(299999));
    Step("Отбрасывание долей копейки", new(300009, 30000, 15000, 285009), Single(300009));
    Step("Ограничение скидки", new(10000, 10000, 15000, 15000), Single(10000, true));
    Check("Нулевая стоимость позиции", 0L, Calculator.Position(0, 5));
    Check("64-битное произведение", 9000000000L, Calculator.Position(3000000000, 3));
    Check("Запятая", 12345L, Money.Parse("123,45"));
    Check("Точка", 12340L, Money.Parse(" 123.4 "));
    foreach (string invalid in new[] { "1.234", "-1", "", "1,2.3", "12-", "1e2" })
        Reject<FormatException>($"Неверная цена «{invalid}»", () => Money.Parse(invalid));
    Reject<OverflowException>("Цена вне диапазона", () => Money.Parse("92233720368547758.08"));
    var cart = new Cart();
    Reject<ArgumentException>("Пустое название", () => cart.Add(" ", 1, 1));
    Reject<ArgumentOutOfRangeException>("Отрицательная цена", () => cart.Add("X", -1, 1));
    Reject<ArgumentOutOfRangeException>("Нулевое количество", () => cart.Add("X", 1, 0));
    Reject<ArgumentOutOfRangeException>("Несуществующий номер", () => cart.Remove(0));
    cart.Add("X", long.MaxValue, 1);
    Reject<OverflowException>("Переполнение суммы", () => cart.Add("Y", 1, 1));
    Reject<OverflowException>("Переполнение позиции", () => cart.Change(0, 2));
    Check("Состав после отказа", 1, cart.Items.Count);
    Check("Количество после отказа", 1, cart.Items[0].Quantity);
    Check("Сумма после отказа", long.MaxValue, cart.Summary.Amount);
    Check("Регистр кода и пробелы", true, cart.ApplyPromo(" sale200 "));
    Check("Неизвестный код", false, cart.ApplyPromo("SALE"));
    Check("Сохранение активного кода", true, cart.Promo);
    cart.ApplyPromo("");
    Check("Снятие кода", false, cart.Promo);

    int passes = 0;
    IEnumerable<Item> Source()
    {
        passes++;
        yield return new("A", 100000, 2);
        yield return new("B", 100000, 1);
    }
    Check("Сумма двух позиций", 300000L, Calculator.Total(Source(), false).Amount);
    Check("Один проход по позициям в Total", 1, passes);
}

Scenario();
Console.WriteLine($"Проверок: {count}. Ошибок: {errors}.");
return errors == 0 ? 0 : 1;
