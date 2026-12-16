using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class EditOrderPage : UserControl, INavigablePage, IBackAwarePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private readonly int _orderId;
    private readonly OrderDraft _draft = new();
    private bool _loaded;
    private bool _isLoading = true;

    public string PageTitle => "Редактирование заказа";

    public EditOrderPage(MainWindow host, int orderId)
    {
        _host = host;
        _orderId = orderId;
        InitializeComponent();
        _isLoading = false;
    }

    public void OnNavigatedTo()
    {
        if (!AppSession.IsAdministrator)
        {
            MessageService.ShowWarning(
                _host,
                "Редактирование заказов доступно только администратору. Войдите под учётной записью администратора.");
            return;
        }

        if (!_loaded)
        {
            LoadOrderForEdit();
        }

        RefreshItems();
    }

    private void LoadOrderForEdit()
    {
        _isLoading = true;
        try
        {
            var details = _repository.GetOrderDetails(_orderId);
            if (details == null)
            {
                MessageService.ShowError(
                    _host,
                    $"Заказ №{_orderId} не найден. Возможно, он был удалён другим пользователем. Вернитесь к списку заказов и обновите данные.");
                return;
            }

            _draft.OrderId = details.OrderId;
            _draft.CustomerId = details.CustomerId;
            _draft.OrderDate = details.OrderDate.Date;
            _draft.Items.Clear();
            _draft.OriginalQuantities.Clear();
            foreach (var item in details.Items)
            {
                _draft.Items.Add(new CartItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Manufacturer = item.Manufacturer,
                    SizeId = item.SizeId,
                    SizeValue = item.SizeValue,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                });
                _draft.OriginalQuantities[(item.ProductId, item.SizeId)] = item.Quantity;
            }

            OrderNumberText.Text = $"Заказ №{details.OrderId}";
            CustomerText.Text = $"Клиент: {details.CustomerFullName}";
            OrderDatePicker.SelectedDate = _draft.OrderDate;
            _loaded = true;
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось загрузить заказ для редактирования. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void RefreshItems()
    {
        ItemsGrid.ItemsSource = null;
        ItemsGrid.ItemsSource = _draft.Items.ToList();
        TotalText.Text = $"Итого: {_draft.TotalDisplay} ({_draft.PositionsCount} поз., {_draft.TotalQuantity} пар)";
    }

    private void OrderDatePicker_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && OrderDatePicker.SelectedDate.HasValue)
        {
            _draft.OrderDate = OrderDatePicker.SelectedDate.Value.Date;
        }
    }

    private void AddProductButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdministrator)
        {
            MessageService.ShowWarning(_host, "Редактирование заказов доступно только администратору.");
            return;
        }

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
                    $"С учётом редактируемого заказа доступно: {maxAllowed} шт., в заказе уже {item.Quantity} шт. Увеличить количество нельзя.");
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
        if (!AppSession.IsAdministrator)
        {
            MessageService.ShowWarning(_host, "Редактирование заказов доступно только администратору.");
            return;
        }

        if (!_loaded)
        {
            MessageService.ShowError(
                _host,
                "Данные заказа не загружены. Вернитесь к списку заказов и повторите попытку редактирования.");
            return;
        }

        if (!OrderDatePicker.SelectedDate.HasValue)
        {
            MessageService.ShowError(
                _host,
                "Не указана дата заказа. Выберите дату заказа в поле «Дата заказа» и повторите сохранение. Дата не может быть пустой.");
            OrderDatePicker.Focus();
            return;
        }

        if (_draft.Items.Count == 0)
        {
            MessageService.ShowWarning(
                _host,
                "Заказ должен содержать хотя бы одну товарную позицию. Добавьте товар или отмените редактирование, чтобы сохранить заказ без изменений.");
            return;
        }

        var newOrderDate = OrderDatePicker.SelectedDate.Value.Date;
        var confirmed = MessageService.ConfirmWarning(
            _host,
            $"Сохранить изменения заказа №{_orderId}? Дата заказа: {newOrderDate:dd.MM.yyyy}, сумма заказа: {_draft.TotalDisplay}. " +
            "Количество доступных товаров на складе будет пересчитано с учётом изменений состава заказа.");
        if (!confirmed)
        {
            return;
        }

        try
        {
            _repository.UpdateOrder(_orderId, newOrderDate, _draft.Items.ToList());
            MessageService.ShowInfo(
                _host,
                $"Изменения заказа №{_orderId} сохранены. Доступное количество товаров на складе пересчитано.");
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
                "Не удалось сохранить изменения заказа. Проверьте подключение к базе данных и повторите попытку.\n\n" +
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
        if (!_loaded)
        {
            return true;
        }

        return MessageService.ConfirmWarning(
            _host,
            $"Отменить редактирование заказа №{_orderId}? Несохранённые изменения будут потеряны, данные заказа останутся прежними.");
    }
}
