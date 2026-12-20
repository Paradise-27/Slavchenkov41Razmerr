using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Slavchenkov41Razmerr
{
    public partial class OrderWindow : Window
    {
        private List<OrderProduct> selectedOrderProducts;
        private List<Product> selectedProducts;
        private User _currentUser;
        private int _orderID;
        private int _deliveryDays = 6;

        public OrderWindow(List<OrderProduct> selectedOrderProducts, List<Product> selectedProducts, User user, int orderID)
        {
            InitializeComponent();

            this.selectedOrderProducts = selectedOrderProducts;
            this.selectedProducts = selectedProducts;
            this._currentUser = user;
            this._orderID = orderID;

            PickupCombo.ItemsSource = Slavchenkov41Entities.GetContext().PickupPoint.ToList();

            if (_currentUser != null)
                ClientTB.Text = $"{_currentUser.UserSurname} {_currentUser.UserName} {_currentUser.UserPatronymic}";
            else
                ClientTB.Text = "Гость";

            TBOrderID.Text = _orderID.ToString();

            foreach (Product p in selectedProducts)
            {
                var op = selectedOrderProducts.FirstOrDefault(q => q.ProductArticleNumber == p.ProductArticleNumber);
                p.Quantity = op != null ? op.count : 1;
            }

            ShoeListView.ItemsSource = selectedProducts;
            OrderDP.SelectedDate = DateTime.Now;

            SetDeliveryDate();
            CalculateTotals();
        }

        private void SetDeliveryDate()
        {
            bool allInStock = selectedProducts.All(
                p => p.ProductQuantityInStock > 3 && p.Quantity <= p.ProductQuantityInStock);
            _deliveryDays = allInStock ? 3 : 6;
            DeliveryDP.SelectedDate = DateTime.Today.AddDays(_deliveryDays);
        }


        private void CalculateTotals()
        {
            decimal totalWithoutDiscount = 0;
            decimal totalDiscount = 0;

            foreach (var prod in selectedProducts)
            {
                decimal itemTotal = prod.ProductCost * prod.Quantity;
                decimal discountPercent = prod.ProductDiscountAmount;
                decimal itemDiscount = itemTotal * discountPercent / 100m;

                totalWithoutDiscount += itemTotal;
                totalDiscount += itemDiscount;
            }

            decimal finalSum = totalWithoutDiscount - totalDiscount;
            TotalSumTB.Text = $"Сумма заказа: {finalSum:0.00} руб.";
            TotalDiscountTB.Text = $"Скидка: {totalDiscount:0.00} руб.";
        }

        private void BtnPlus_Click(object sender, RoutedEventArgs e)
        {
            var prod = (sender as Button).DataContext as Product;
            if (prod == null) return;

            prod.Quantity++;
            var selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
            if (selectedOP != null)
                selectedOP.count++;

            SetDeliveryDate();
            CalculateTotals();
            ShoeListView.Items.Refresh();
        }

        private void BtnMinus_Click(object sender, RoutedEventArgs e)
        {
            var prod = (sender as Button).DataContext as Product;
            if (prod == null) return;

            prod.Quantity--;
            var selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);

            if (prod.Quantity <= 0)
            {
                selectedProducts.Remove(prod);
                if (selectedOP != null)
                    selectedOrderProducts.Remove(selectedOP);
            }
            else if (selectedOP != null)
            {
                selectedOP.count--;
            }

            if (selectedProducts.Count == 0)
            {
                this.Close();
                return;
            }

            SetDeliveryDate();
            CalculateTotals();
            ShoeListView.Items.Refresh();
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var prod = (sender as Button).DataContext as Product;
            if (prod == null) return;

            selectedProducts.Remove(prod);
            var selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
            if (selectedOP != null)
                selectedOrderProducts.Remove(selectedOP);

            if (selectedProducts.Count == 0)
            {
                this.Close();
                return;
            }

            SetDeliveryDate();
            CalculateTotals();
            ShoeListView.Items.Refresh();
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (PickupCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите пункт выдачи!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var context = Slavchenkov41Entities.GetContext();
                var selectedPickup = PickupCombo.SelectedItem as PickupPoint;

                // Генерация случайного 3-значного кода получения
                Random rnd = new Random();
                int code = rnd.Next(100, 1000);

                Order newOrder = new Order
                {
                    OrderStatus = "Новый",
                    OrderDate = OrderDP.SelectedDate ?? DateTime.Now,
                    OrderDeliveryDate = DeliveryDP.SelectedDate ?? DateTime.Now.AddDays(6),
                    OrderPickupPointID = selectedPickup.PickupPointID,
                    OrderCode = code,
                    ClientID = _currentUser != null ? (int?)_currentUser.UserID : null
                };

                context.Order.Add(newOrder);
                context.SaveChanges();

                foreach (var op in selectedOrderProducts)
                {
                    op.OrderID = newOrder.OrderID;
                    context.OrderProduct.Add(op);
                }
                context.SaveChanges();

                MessageBox.Show(
                    $"Заказ №{newOrder.OrderID} успешно оформлен!\n" +
                    $"Срок доставки: {_deliveryDays} дн. (до {newOrder.OrderDeliveryDate:dd.MM.yyyy})\n" +
                    $"Код получения: {code}",
                    "Талон заказа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);


                // Очищаем корзину и закрываем окно
                selectedProducts.Clear();
                selectedOrderProducts.Clear();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении заказа: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}