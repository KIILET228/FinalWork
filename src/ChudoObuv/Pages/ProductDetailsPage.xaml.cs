using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class ProductDetailsPage : UserControl, INavigablePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private readonly int _productId;
    private readonly OrderDraft? _staffDraft;
    private readonly UserControl? _staffReturnPage;
    private Product? _product;
    private List<SizeStockItem> _stockItems = new();
    private bool _isLoading = true;

    public string PageTitle => "Просмотр товара";

    public ProductDetailsPage(MainWindow host, int productId)
        : this(host, productId, null, null)
    {
    }

    public ProductDetailsPage(MainWindow host, int productId, OrderDraft? staffDraft, UserControl? staffReturnPage)
    {
        _host = host;
        _productId = productId;
        _staffDraft = staffDraft;
        _staffReturnPage = staffReturnPage;
        InitializeComponent();
        _isLoading = false;
    }

    public void OnNavigatedTo()
    {
        _isLoading = true;
        try
        {
            _product = _repository.GetProduct(_productId);
            if (_product == null)
            {
                MessageService.ShowError(
                    _host,
                    $"Товар с идентификатором {_productId} не найден в каталоге. Возможно, данные каталога были изменены. Вернитесь к списку товаров и выберите другой товар.");
                return;
            }

            _stockItems = _repository.GetStockItems(_productId);
            PopulateProduct();
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось загрузить данные товара из базы данных. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
        finally
        {
            _isLoading = false;
        }

        if (_product != null)
        {
            UpdateAuthorizationUi();
            UpdateSelectedSizeInfo();
        }
    }

    private void PopulateProduct()
    {
        if (_product == null)
        {
            return;
        }

        ProductImage.Source = _product.ImageSource;
        ProductNameText.Text = _product.Name;
        ManufacturerText.Text = $"Производство: {_product.Manufacturer}";
        CategoryText.Text = $"Категория: {_product.CategoryName} / {_product.SubcategoryName}";
        PriceText.Text = _product.PriceDisplay;
        DiscountText.Text = _product.HasOrdersInPreviousMonth
            ? "Скидка не предоставляется: по товару есть заказы в предыдущем календарном месяце."
            : $"Скидка 25%: заказов в предыдущем календарном месяце нет. Базовая цена: {_product.BasePriceDisplay}.";
        StockSummaryText.Text = $"Доступно для заказа: {_product.TotalQuantity} шт. (количество: {_product.StockLabel})";
        CompositionText.Text = _product.Composition;
        DescriptionText.Text = _product.Description;
        SizeRangeText.Text = _stockItems.Count > 0
            ? $"Размерный ряд: {string.Join(", ", _stockItems.Select(item => item.SizeText))}"
            : "Размерный ряд: нет данных о размерах";

        var availableSizes = _stockItems.Where(item => item.Quantity > 0).ToList();
        AvailableSizesComboBox.ItemsSource = availableSizes;
        AvailableSizesComboBox.SelectedIndex = availableSizes.Count > 0 ? 0 : -1;
    }

    private void UpdateAuthorizationUi()
    {
        var isAuthorized = AppSession.IsAuthorized;
        OrderPanel.Visibility = isAuthorized ? Visibility.Visible : Visibility.Collapsed;
        UnauthorizedPanel.Visibility = isAuthorized ? Visibility.Collapsed : Visibility.Visible;

        if (!isAuthorized)
        {
            return;
        }

        var isStaffDraftMode = _staffDraft != null;
        OrderModeHintText.Text = isStaffDraftMode
            ? "Выберите размер и количество товара, затем нажмите «Добавить в заказ». После добавления откроется формируемый заказ."
            : "Выберите доступный размер и количество пар, затем добавьте товар в заказ. Заказ можно подтвердить на странице оформления.";
        GoToCartButton.Visibility = isStaffDraftMode ? Visibility.Collapsed : Visibility.Visible;
        RefreshCartSummary();
    }

    private OrderDraft? GetTargetDraft() =>
        _staffDraft ?? (AppSession.IsAuthorized ? AppSession.Cart : null);

    private void RefreshCartSummary()
    {
        var draft = GetTargetDraft();
        if (draft == null)
        {
            return;
        }

        if (_staffDraft != null)
        {
            CartSummaryText.Text = draft.Items.Count == 0
                ? "В формируемом заказе пока нет товарных позиций."
                : $"В формируемом заказе: {draft.PositionsCount} поз., {draft.TotalQuantity} пар на сумму {draft.TotalDisplay}";
            return;
        }

        var cart = AppSession.Cart;
        CartSummaryText.Text = cart.Items.Count == 0
            ? "В заказе пока нет товарных позиций."
            : $"В заказе: {cart.PositionsCount} поз., {cart.TotalQuantity} пар на сумму {cart.TotalDisplay}";
        GoToCartButton.IsEnabled = cart.Items.Count > 0;
    }

    private void UpdateSelectedSizeInfo()
    {
        if (_product == null)
        {
            return;
        }

        var draft = GetTargetDraft();
        if (AvailableSizesComboBox.SelectedItem is not SizeStockItem selected || draft == null)
        {
            AvailableQuantityText.Text = "Нет доступных для заказа размеров. Выберите другую модель.";
            AddToOrderButton.IsEnabled = false;
            QuantityTextBox.IsEnabled = false;
            return;
        }

        var maxAllowed = draft.GetMaxAllowedQuantity(_product.ProductId, selected.SizeId, selected.Quantity);
        var alreadyInDraft = draft.Find(_product.ProductId, selected.SizeId)?.Quantity ?? 0;
        var remaining = Math.Max(maxAllowed - alreadyInDraft, 0);
        AvailableQuantityText.Text = remaining > 0
            ? $"Доступно для добавления: {remaining} шт. (на складе: {selected.Quantity} шт., уже в заказе: {alreadyInDraft} шт.)"
            : $"Весь доступный остаток этого размера уже добавлен в заказ ({alreadyInDraft} шт.). Уменьшите количество в заказе или выберите другой размер.";
        AddToOrderButton.IsEnabled = remaining > 0;
        QuantityTextBox.IsEnabled = remaining > 0;
        if (remaining > 0)
        {
            if (!int.TryParse(QuantityTextBox.Text, out var currentQuantity) ||
                currentQuantity <= 0 || currentQuantity > remaining)
            {
                QuantityTextBox.Text = "1";
            }
        }
    }

    private void AvailableSizesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading)
        {
            UpdateSelectedSizeInfo();
        }
    }

    private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !char.IsDigit(character));
    }

    private void QuantityTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        var text = e.DataObject.GetData(DataFormats.Text) as string;
        if (string.IsNullOrEmpty(text) || text.Any(character => !char.IsDigit(character)))
        {
            e.CancelCommand();
        }
    }

    private void AddToOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (_product == null)
        {
            return;
        }

        var draft = GetTargetDraft();
        if (draft == null)
        {
            return;
        }

        if (AvailableSizesComboBox.SelectedItem is not SizeStockItem selectedSize)
        {
            MessageService.ShowWarning(
                _host,
                "Не выбран размер обуви. Выберите доступный размер из выпадающего списка и повторите добавление товара в заказ.");
            return;
        }

        var quantityText = QuantityTextBox.Text.Trim();
        if (!int.TryParse(quantityText, out var quantity) || quantity <= 0)
        {
            MessageService.ShowError(
                _host,
                "Некорректное количество товара. Введите целое положительное число (например, 1, 2 или 3) и повторите попытку.");
            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }

        var maxAllowed = draft.GetMaxAllowedQuantity(_product.ProductId, selectedSize.SizeId, selectedSize.Quantity);
        var alreadyInDraft = draft.Find(_product.ProductId, selectedSize.SizeId)?.Quantity ?? 0;
        var remaining = Math.Max(maxAllowed - alreadyInDraft, 0);
        if (quantity > remaining)
        {
            MessageService.ShowWarning(
                _host,
                $"Нельзя добавить {quantity} шт. товара «{_product.Name}» размера {selectedSize.SizeText}: доступно для добавления {remaining} шт. " +
                $"На складе числится {selectedSize.Quantity} шт., в заказе уже {alreadyInDraft} шт. Уменьшите количество и повторите попытку.");
            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }

        draft.AddOrUpdate(
            _product.ProductId,
            _product.Name,
            _product.Manufacturer,
            selectedSize.SizeId,
            selectedSize.SizeValue,
            quantity,
            _product.PriceWithDiscount);

        MessageService.ShowInfo(
            _host,
            $"Товар «{_product.Name}» (производитель: {_product.Manufacturer}) размера {selectedSize.SizeText} в количестве {quantity} шт. добавлен в заказ.");

        if (_staffDraft != null)
        {
            if (_staffReturnPage != null)
            {
                _host.GoBackTo(_staffReturnPage);
            }

            return;
        }

        QuantityTextBox.Text = "1";
        RefreshCartSummary();
        UpdateSelectedSizeInfo();
    }

    private void GoToCartButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAuthorized)
        {
            return;
        }

        if (AppSession.Cart.Items.Count == 0)
        {
            MessageService.ShowWarning(
                _host,
                "Заказ пуст. Выберите размер и количество товара, добавьте товар в заказ, после чего повторите переход к оформлению.");
            return;
        }

        _host.Navigate(new CartPage(_host), "Оформление заказа");
    }

    private void LoginForOrderButton_Click(object sender, RoutedEventArgs e)
    {
        _host.Navigate(new LoginPage(_host, _productId), "Вход в систему");
    }
}
