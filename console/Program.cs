using Order;
using System.Runtime.InteropServices;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
if (args.Contains("--asm"))
{
    try
    {
        foreach (var (price, qty) in new (long, int)[] { (150000, 2), (299900, 1), (12345, 3), (0, 5), (3000000000, 3) })
        {
            long cs = Calculator.Position(price, qty);
            long asm = Native.Position(price, qty);
            Console.WriteLine($"{price} x {qty}: C#={cs}, ASM={asm}  {(cs == asm ? "OK" : "ОШИБКА")}");
            if (cs != asm) Environment.ExitCode = 1;
        }
    }
    catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
    {
        Console.Error.WriteLine("Нужна библиотека position для x64. Инструкция по сборке приведена в README.md.");
        Environment.ExitCode = 1;
    }
    return;
}

var cart = new Cart();
while (true)
{
    Console.WriteLine("\n1. Добавить  2. Количество  3. Удалить  4. Промокод  0. Выход");
    for (int i = 0; i < cart.Items.Count; i++)
    {
        var item = cart.Items[i];
        Console.WriteLine($"{i + 1}. {item.Name}: {Money.Format(item.Price)} руб. x {item.Quantity}");
    }
    var r = cart.Summary;
    Console.WriteLine($"Промокод: {(cart.Promo ? "SALE200" : "нет")}");
    Console.WriteLine($"Товары: {Money.Format(r.Amount)} руб.   Скидка: {Money.Format(r.Discount)} руб.");
    Console.WriteLine($"Доставка: {Money.Format(r.Delivery)} руб.   Итого: {Money.Format(r.Final)} руб.");
    try
    {
        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                var name = Read("Название");
                var price = Money.Parse(Read("Цена в рублях"));
                cart.Add(name, price, int.Parse(Read("Количество")));
                break;
            case "2":
                int index = int.Parse(Read("Номер")) - 1;
                cart.Change(index, int.Parse(Read("Количество")));
                break;
            case "3":
                cart.Remove(int.Parse(Read("Номер")) - 1);
                break;
            case "4":
                if (!cart.ApplyPromo(Read("Промокод (Enter для отмены)")))
                    Console.WriteLine("Неизвестный промокод. Скидка не изменена.");
                break;
            case "0":
            case null:
                return;
            default:
                Console.WriteLine("Выберите пункт от 0 до 4.");
                break;
        }
    }
    catch (EndOfStreamException) { return; }
    catch (OverflowException) { Console.WriteLine("Слишком большое число. Корзина не изменена."); }
    catch (Exception ex) when (ex is ArgumentException or FormatException)
    {
        Console.WriteLine("Проверьте название, номер, цену и целое количество больше нуля.");
    }
}

static string Read(string label)
{
    Console.Write($"{label}: ");
    return Console.ReadLine() ?? throw new EndOfStreamException();
}

static class Native
{
    [DllImport("position", EntryPoint = "position", CallingConvention = CallingConvention.Cdecl)]
    public static extern long Position(long price, int quantity);
}
