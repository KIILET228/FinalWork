using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Controls;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class CatalogPage : UserControl, INavigablePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private List<Product> _allProducts = new();
    private bool _isInitializing = true;

    public string PageTitle => "Каталог обуви";

    public CatalogPage(MainWindow host)
    {
        _host = host;
        InitializeComponent();
        _isInitializing = false;
    }

    public void OnNavigatedTo()
    {
        LoadCatalog();
        UpdateAuthorizationUi();
        ApplyFilters();
    }

    private void LoadCatalog()
    {
        _isInitializing = true;
        var selectedCategoryId = (CategoryComboBox.SelectedItem as Category)?.CategoryId ?? 0;
        try
        {
            _allProducts = _repository.GetProducts(DateTime.Today);
            var categories = new List<Category>
            {
                new() { CategoryId = 0, CategoryName = "Все категории" }
            };
            categories.AddRange(_repository.GetCategories());

            CategoryComboBox.ItemsSource = categories;
            var matchingCategory = categories.FirstOrDefault(category => category.CategoryId == selectedCategoryId);
            CategoryComboBox.SelectedItem = matchingCategory ?? categories[0];
        }
        catch (Exception ex)
        {
            _allProducts = new List<Product>();
            CategoryComboBox.ItemsSource = new List<Category>
            {
                new() { CategoryId = 0, CategoryName = "Все категории" }
            };
            CategoryComboBox.SelectedIndex = 0;
            MessageService.ShowError(
                _host,
                "Не удалось загрузить каталог товаров. Проверьте подключение к базе данных и убедитесь, что скрипт database/create_database.sql выполнен.\n\n" +
                $"Подробности: {ex.Message}");
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private void UpdateAuthorizationUi()
    {
        if (AppSession.IsAuthorized)
        {
            FilterPanel.Visibility = Visibility.Visible;
            CartSummaryPanel.Visibility = Visibility.Visible;
            RefreshCartSummary();
        }
        else
        {
            FilterPanel.Visibility = Visibility.Collapsed;
            CartSummaryPanel.Visibility = Visibility.Collapsed;
        }
    }

    private void RefreshCartSummary()
    {
        var cart = AppSession.Cart;
        CartSummaryText.Text = cart.Items.Count == 0
            ? "Заказ не сформирован. Нажмите на товар в каталоге, чтобы выбрать размер и количество."
            : $"В заказе: {cart.PositionsCount} поз., {cart.TotalQuantity} пар на сумму {cart.TotalDisplay}";
        GoToCartButton.IsEnabled = cart.Items.Count > 0;
    }

    private void ApplyFilters()
    {
        IEnumerable<Product> query = _allProducts;

        if (AppSession.IsAuthorized)
        {
            var searchText = SearchTextBox.Text.Trim();
            if (!string.IsNullOrEmpty(searchText))
            {
                query = query.Where(product =>
                    product.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                    product.Description.Contains(searchText, StringComparison.OrdinalIgnoreCase));
            }

            if (CategoryComboBox.SelectedItem is Category category && category.CategoryId != 0)
            {
                query = query.Where(product => product.CategoryId == category.CategoryId);
            }

            var sortTag = (SortComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "default";
            query = sortTag switch
            {
                "asc" => query.OrderBy(product => product.PriceWithDiscount).ThenBy(product => product.Name),
                "desc" => query.OrderByDescending(product => product.PriceWithDiscount).ThenBy(product => product.Name),
                _ => query.OrderBy(product => product.Name)
            };
        }
        else
        {
            query = query.OrderBy(product => product.Name);
        }

        var result = query.ToList();
        ProductsItems.ItemsSource = result;
        EmptyText.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        if (AppSession.IsAuthorized)
        {
            RefreshCartSummary();
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing)
        {
            ApplyFilters();
        }
    }

    private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitializing)
        {
            ApplyFilters();
        }
    }

    private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitializing)
        {
            ApplyFilters();
        }
    }

    private void ProductCard_ProductSelected(object? sender, EventArgs e)
    {
        if (sender is ProductCard { DataContext: Product product })
        {
            _host.Navigate(new ProductDetailsPage(_host, product.ProductId), "Просмотр товара");
        }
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
                "Заказ пуст. Нажмите на товар в каталоге, выберите доступный размер и количество, добавьте товар в заказ, после чего повторите переход к оформлению.");
            return;
        }

        _host.Navigate(new CartPage(_host), "Оформление заказа");
    }
}
