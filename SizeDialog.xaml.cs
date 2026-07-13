using System.Windows;
using System.Threading;

namespace DockMini;

public partial class SizeDialog : Window
{
    public double ResultWidth { get; private set; }
    public double ResultHeight { get; private set; }

    public SizeDialog(double width, double height)
    {
        InitializeComponent();
        WidthTextBox.Text = width.ToString("0");
        HeightTextBox.Text = height.ToString("0");
        WidthTextBox.Focus();
        WidthTextBox.SelectAll();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        if (double.TryParse(WidthTextBox.Text, out double w) && w >= 50 && w <= 2000 &&
            double.TryParse(HeightTextBox.Text, out double h) && h >= 20 && h <= 2000)
        {
            ResultWidth = w;
            ResultHeight = h;
            DialogResult = true;
            Close();
        }
        else
        {
            MessageBox.Show("请输入有效的尺寸！\n宽度范围：50-2000\n高度范围：20-2000", "输入错误", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static (double width, double height)? Show(double width, double height)
    {
        double resultW = 0;
        double resultH = 0;
        bool ok = false;

        var thread = new Thread(() =>
        {
            var dialog = new SizeDialog(width, height);
            if (dialog.ShowDialog() == true)
            {
                resultW = dialog.ResultWidth;
                resultH = dialog.ResultHeight;
                ok = true;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (ok)
            return (resultW, resultH);
        else
            return null;
    }
}
