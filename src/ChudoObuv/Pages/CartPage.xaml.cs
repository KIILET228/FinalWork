using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class CartPage : UserControl, INavigablePage, IBackAwarePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();

    public string PageTitle => "Оформление заказа";

    public CartPage(MainWindow host)
    {
        _host = host;
        InitializeComponent();
    }

    public void OnNavigatedTo()
    {
        var user = AppSession.CurrentUser;
        CustomerInfoText.Text = user == null
            ? "Клиент: не авторизован"
            : $"Клиент: {user.FullName}";
        OrderDateInfoText.Text = $"Дата оформления заказа: {DateTime.Today:dd.MM.yyyy}";
        RefreshItems();
    }

    private void RefreshItems()
    {
        CartGrid.ItemsSource = null;
        CartGrid.ItemsSource = AppSession.Cart.Items.ToList();
        TotalText.Text = $"Итого к оплате: {AppSession.Cart.TotalDisplay} ({AppSession.Cart.TotalQuantity} пар)";
        ConfirmOrderButton.IsEnabled = AppSession.Cart.Items.Count > 0;
    }

    private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CartItem item })
        {
            return;
        }

        try
        {
            var available = _repository.GetAvailableQuantity(item.ProductId, item.SizeId);
            var newQuantity = item.Quantity + 1;
            if (newQuantity > available)
            {
                MessageService.ShowWarning(
                    _host,
                    $"Недостаточно товара «{item.ProductName}» (производитель: {item.Manufacturer}) размера {item.SizeText} на складе. " +
                    $"Доступно для заказа: {available} шт., в заказе уже {item.Quantity} шт. Увеличить количество нельзя. " +
                    "Уменьшите количество или выберите другой товар.");
                return;
            }

            item.Quantity = newQuantity;
            RefreshItems();
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось проверить доступное количество товара. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }

    private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CartItem item })
        {
            return;
        }

        if (item.Quantity > 1)
        {
            item.Quantity--;
        }

        RefreshItems();
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CartItem item })
        {
            return;
        }

        AppSession.Cart.Items.Remove(item);
        RefreshItems();
    }

    private void ConfirmOrderButton_Click(object sender, RoutedEventArgs e)
    {
        var user = AppSession.CurrentUser;
        if (user == null)
        {
            MessageService.ShowWarning(_host, "Для оформления заказа необходимо войти в систему.");
            return;
        }

        var cart = AppSession.Cart;
        if (cart.Items.Count == 0)
        {
            MessageService.ShowWarning(
                _host,
                "Заказ пуст. Вернитесь в каталог, выберите товар, укажите размер и количество, добавьте товар в заказ и повторите подтверждение.");
            return;
        }

        var confirmed = MessageService.ConfirmWarning(
            _host,
            $"Подтвердить оформление заказа на сумму {cart.TotalDisplay} ({cart.TotalQuantity} пар)? " +
            "После подтверждения заказ будет сохранён, а количество доступных товаров на складе уменьшится. " +
            "Изменить или удалить заказ сможет только менеджер или администратор.");
        if (!confirmed)
        {
            return;
        }

        try
        {
            var orderId = _repository.CreateOrder(user.UserId, cart.Items.ToList(), DateTime.Today);
            cart.Items.Clear();
            MessageService.ShowInfo(
                _host,
                $"Заказ №{orderId} успешно оформлен. Дата заказа: {DateTime.Today:dd.MM.yyyy}. " +
                "Данные каталога обновлены с учётом нового доступного количества товаров.");
            _host.Navigate(new CatalogPage(_host), "Каталог обуви", clearHistory: true);
        }
        catch (OrderValidationException ex)
        {
            MessageService.ShowError(_host, ex.Message);
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось оформить заказ. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }

    private void ContinueShoppingButton_Click(object sender, RoutedEventArgs e)
    {
        _host.Navigate(new CatalogPage(_host), "Каталог обуви", clearHistory: true);
    }

    private void CancelOrderButton_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = MessageService.ConfirmWarning(
            _host,
            "Отменить заказ? Все добавленные в заказ товарные позиции будут удалены, заказ не будет сохранён.");
        if (!confirmed)
        {
            return;
        }

        AppSession.Cart.Items.Clear();
        _host.Navigate(new CatalogPage(_host), "Каталог обуви", clearHistory: true);
    }

    public bool ConfirmLeave()
    {
        if (AppSession.Cart.Items.Count == 0)
        {
            return true;
        }

        var confirmed = MessageService.ConfirmWarning(
            _host,
            "Отменить оформление заказа? Все добавленные в заказ товарные позиции будут удалены из корзины.");
        if (confirmed)
        {
            AppSession.Cart.Items.Clear();
        }

        return confirmed;
    }
}
