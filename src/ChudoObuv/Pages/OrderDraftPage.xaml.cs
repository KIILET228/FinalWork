using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class OrderDraftPage : UserControl, INavigablePage, IBackAwarePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private readonly OrderDraft _draft = new() { OrderDate = DateTime.Today };
    private bool _isLoading;

    public string PageTitle => "Добавление заказа";

    public OrderDraftPage(MainWindow host)
    {
        _host = host;
        _draft.CustomerId = AppSession.CurrentUser?.UserId ?? 0;
        InitializeComponent();
    }

    public void OnNavigatedTo()
    {
        _isLoading = true;
        try
        {
            var users = _repository.GetUsers();
            CustomerComboBox.ItemsSource = users;
            CustomerComboBox.SelectedValue = _draft.CustomerId;
            if (CustomerComboBox.SelectedItem == null && users.Count > 0)
            {
                CustomerComboBox.SelectedIndex = 0;
                _draft.CustomerId = users[0].UserId;
            }
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось загрузить список пользователей (клиентов) для оформления заказа. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
        finally
        {
            _isLoading = false;
        }

        OrderDateText.Text = $"Дата заказа: {_draft.OrderDate:dd.MM.yyyy} (текущая дата)";
        RefreshItems();
    }

    private void RefreshItems()
    {
        ItemsGrid.ItemsSource = null;
        ItemsGrid.ItemsSource = _draft.Items.ToList();
        TotalText.Text = $"Итого: {_draft.TotalDisplay} ({_draft.PositionsCount} поз., {_draft.TotalQuantity} пар)";
    }

    private void CustomerComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && CustomerComboBox.SelectedItem is User user)
        {
            _draft.CustomerId = user.UserId;
        }
    }

    private void AddProductButton_Click(object sender, RoutedEventArgs e)
    {
        _host.Navigate(new ProductSelectionPage(_host, _draft, this), "Выбор товара для заказа");
    }

    private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CartItem item })
        {
            return;
        }

        try
        {
            var currentStock = _repository.GetAvailableQuantity(item.ProductId, item.SizeId);
            var maxAllowed = _draft.GetMaxAllowedQuantity(item.ProductId, item.SizeId, currentStock);
            var newQuantity = item.Quantity + 1;
            if (newQuantity > maxAllowed)
            {
                MessageService.ShowWarning(
                    _host,
                    $"Недостаточно товара «{item.ProductName}» (производитель: {item.Manufacturer}) размера {item.SizeText} на складе. " +
                    $"Доступно для заказа: {maxAllowed} шт., в заказе уже {item.Quantity} шт. Увеличить количество нельзя.");
                return;
            }

            item.Quantity = newQuantity;
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось проверить доступное количество товара. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
            return;
        }

        RefreshItems();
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

        _draft.Items.Remove(item);
        RefreshItems();
    }

    private void SaveOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (CustomerComboBox.SelectedItem is not User customer)
        {
            MessageService.ShowWarning(
                _host,
                "Не выбран клиент заказа. Выберите ФИО клиента в выпадающем списке и повторите сохранение заказа.");
            return;
        }

        if (_draft.Items.Count == 0)
        {
            MessageService.ShowWarning(
                _host,
                "В заказе нет товарных позиций. Нажмите «Добавить товар», выберите товар, размер и количество, после чего повторите сохранение.");
            return;
        }

        var confirmed = MessageService.ConfirmWarning(
            _host,
            $"Сохранить новый заказ для клиента {customer.FullName} на сумму {_draft.TotalDisplay} ({_draft.TotalQuantity} пар)? " +
            "Заказ будет сохранён, а количество доступных товаров на складе уменьшится.");
        if (!confirmed)
        {
            return;
        }

        try
        {
            var orderId = _repository.CreateOrder(customer.UserId, _draft.Items.ToList(), _draft.OrderDate);
            _draft.Items.Clear();
            MessageService.ShowInfo(
                _host,
                $"Заказ №{orderId} успешно создан. Дата заказа: {_draft.OrderDate:dd.MM.yyyy}. Доступное количество товаров на складе обновлено.");
            _host.GoBack();
        }
        catch (OrderValidationException ex)
        {
            MessageService.ShowError(_host, ex.Message);
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось сохранить заказ. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (ConfirmLeave())
        {
            _host.GoBack();
        }
    }

    public bool ConfirmLeave()
    {
        if (_draft.Items.Count == 0)
        {
            return true;
        }

        var confirmed = MessageService.ConfirmWarning(
            _host,
            "Отменить создание заказа? Все добавленные товарные позиции будут потеряны, заказ не будет сохранён.");
        if (confirmed)
        {
            _draft.Items.Clear();
        }

        return confirmed;
    }
}
