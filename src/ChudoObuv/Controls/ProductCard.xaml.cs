using System.Windows.Controls;
using System.Windows.Input;

namespace ChudoObuv.Controls;

public partial class ProductCard : UserControl
{
    public event EventHandler? ProductSelected;

    public ProductCard()
    {
        InitializeComponent();
    }

    private void CardBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        ProductSelected?.Invoke(this, EventArgs.Empty);
    }
}
