using Order;
using Microsoft.Maui.Controls.Shapes;

namespace OrderMobile;

public sealed class MainPage : ContentPage
{
    private static readonly Color Ink = Color.FromArgb("#162F29");
    private static readonly Color Green = Color.FromArgb("#12634D");
    private static readonly Color Mist = Color.FromArgb("#EDF4F1");
    private readonly Cart cart = new();
    private readonly VerticalStackLayout rows = new() { Spacing = 10 };
    private readonly Entry code = Input("SALE200");
    private readonly Entry name = Input("Название");
    private readonly Entry price = Input("Цена, ₽", true);
    private readonly Entry quantity = Input("Штук", true);
    private readonly Label info = TextLine("", 14);
    private readonly Label details = TextLine("", 16);
    private readonly Label total = TextLine("", 24, true);
    private readonly Label error = TextLine("", 14);

    public MainPage()
    {
        BackgroundColor = Mist;
        cart.Add("Наушники", 150_000, 1);
        cart.Add("Колонка", 150_000, 1);
        quantity.Text = "1";
        error.TextColor = Color.FromArgb("#962A25");
        code.Completed += (_, _) => Apply();
        var form = new VerticalStackLayout
        {
            IsVisible = false, Spacing = 6,
            Children = { name, Pair(price, quantity), error, ActionButton("В корзину", Add) }
        };
        var toggle = ActionButton("+ Добавить товар", () => form.IsVisible = !form.IsVisible, true);
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 24), Spacing = 12,
                Children =
                {
                    TextLine("Корзина", 30, true), rows, toggle, form,
                    Card(new VerticalStackLayout
                    {
                        Spacing = 6, Children =
                        {
                            TextLine("Промокод", 16, true), Pair(code, ActionButton("Применить", Apply)),
                            info, new BoxView { Color = Mist, HeightRequest = 2 },
                            details, total
                        }
                    })
                }
            }
        };
        Refresh();
    }

    private static Entry Input(string hint, bool numeric = false) => new()
    {
        Placeholder = hint, TextColor = Ink, PlaceholderColor = Color.FromArgb("#596D67"),
        Keyboard = numeric ? Keyboard.Numeric : Keyboard.Default,
        BackgroundColor = Colors.White, MinimumWidthRequest = 0
    };

    private static Label TextLine(string value, double size, bool bold = false) => new()
    {
        Text = value, FontSize = size, TextColor = Ink,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None
    };

    private static Button ActionButton(string title, Action run, bool light = false)
    {
        var button = new Button
        {
            Text = title, CornerRadius = 12, MinimumWidthRequest = 44, MinimumHeightRequest = 44,
            Padding = new Thickness(12, 6), FontSize = 14,
            BackgroundColor = light ? Colors.White : Green, TextColor = light ? Green : Colors.White
        };
        button.Clicked += (_, _) => run();
        return button;
    }

    private static Grid Pair(View left, View right)
    {
        var grid = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(left);
        grid.Add(right, 1);
        return grid;
    }

    private static Border Card(View content) => new()
    {
        BackgroundColor = Colors.White, StrokeThickness = 0, Padding = 14,
        StrokeShape = new RoundRectangle { CornerRadius = 16 }, Content = content
    };

    private void Apply()
    {
        if (!cart.ApplyPromo(code.Text ?? ""))
        {
            info.Text = "Неверный код. " + PromoStatus();
            return;
        }
        Refresh();
    }

    private string PromoStatus() => cart.Promo ? "SALE200 активен. Удалите код и примените для отмены."
        : "Код не применён. От 3 000 ₽ действует скидка 10 %.";

    private void Add()
    {
        try
        {
            cart.Add(name.Text ?? "", Money.Parse(price.Text ?? ""), int.Parse(quantity.Text ?? ""));
            name.Text = price.Text = error.Text = "";
            quantity.Text = "1";
            Refresh();
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or OverflowException)
        {
            error.Text = "Проверьте название, цену в рублях и целое количество от 1. Сумма должна помещаться в Int64.";
        }
    }

    private void Change(int index, int value)
    {
        try { cart.Change(index, value); Refresh(); }
        catch (OverflowException) { info.Text = "Слишком большая сумма. Количество не изменилось."; }
    }

    private void Refresh()
    {
        rows.Children.Clear();
        for (int i = 0; i < cart.Items.Count; i++)
        {
            int index = i;
            Item item = cart.Items[i];
            var minus = ActionButton("−", () => Change(index, item.Quantity - 1));
            var plus = ActionButton("+", () => Change(index, item.Quantity + 1));
            minus.IsEnabled = item.Quantity > 1;
            plus.IsEnabled = item.Quantity < int.MaxValue;
            SemanticProperties.SetDescription(minus, "Уменьшить количество, " + item.Name);
            SemanticProperties.SetDescription(plus, "Увеличить количество, " + item.Name);
            var remove = ActionButton("Удалить", () => { cart.Remove(index); Refresh(); }, true);
            var count = TextLine(item.Quantity.ToString(), 16, true);
            count.VerticalOptions = LayoutOptions.Center;
            var stepper = new HorizontalStackLayout { Spacing = 10, Children = { minus, count, plus } };
            long value = Calculator.Position(item.Price, item.Quantity);
            rows.Children.Add(Card(new VerticalStackLayout
            {
                Spacing = 6, Children =
                {
                    Pair(TextLine(item.Name, 18, true), remove),
                    TextLine($"{Money.Format(item.Price)} ₽ × {item.Quantity} = {Money.Format(value)} ₽", 15),
                    stepper
                }
            }));
        }
        if (cart.Items.Count == 0) rows.Children.Add(TextLine("В корзине пока нет товаров.", 16));
        info.Text = PromoStatus();
        var r = cart.Summary;
        var source = r.Amount >= 300_000 ? " (10 %)" : r.Discount > 0 ? " (SALE200)" : "";
        details.Text = $"Товары     {Money.Format(r.Amount)} ₽\nСкидка{source}     −{Money.Format(r.Discount)} ₽\nДоставка     {Money.Format(r.Delivery)} ₽";
        total.Text = $"Итого   {Money.Format(r.Final)} ₽";
    }
}
