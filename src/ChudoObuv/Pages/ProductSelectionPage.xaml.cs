using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Controls;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class ProductSelectionPage : UserControl, INavigablePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private readonly OrderDraft _draft;
    private readonly UserControl _returnPage;
    private List<Product> _allProducts = new();
    private bool _isInitializing = true;

    public string PageTitle => "Выбор товара для заказа";

    public ProductSelectionPage(MainWindow host, OrderDraft draft, UserControl returnPage)
    {
        _host = host;
        _draft = draft;
        _returnPage = returnPage;
        InitializeComponent();
        _isInitializing = false;
    }

    public void OnNavigatedTo()
    {
        try
        {
            _allProducts = _repository.GetProducts(DateTime.Today);
        }
        catch (Exception ex)
        {
            _allProducts = new List<Product>();
            MessageService.ShowError(
                _host,
                "Не удалось загрузить каталог товаров для выбора. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var searchText = SearchTextBox.Text.Trim();
        IEnumerable<Product> query = _allProducts;
        if (!string.IsNullOrEmpty(searchText))
        {
            query = query.Where(product =>
                product.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase));
        }

        var result = query.OrderBy(product => product.Name).ToList();
        ProductsItems.ItemsSource = result;
        EmptyText.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing)
        {
            ApplyFilter();
        }
    }

    private void ProductCard_ProductSelected(object? sender, EventArgs e)
    {
        if (sender is ProductCard { DataContext: Product product })
        {
            _host.Navigate(
                new ProductDetailsPage(_host, product.ProductId, _draft, _returnPage),
                "Просмотр товара");
        }
    }
}
