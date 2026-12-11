using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Slavchenkov41Razmerr
{
    public partial class ProductPage : Page
    {
        private User _currentUser;
        private List<OrderProduct> selectedOrderProducts = new List<OrderProduct>();
        private List<Product> selectedProducts = new List<Product>();
        private int newOrderID;

        public ProductPage(User user)
        {
            InitializeComponent();
            _currentUser = user;

            if (user != null)
            {
                FIOTB.Text = "Вы авторизованы как " + user.UserSurname + " " + user.UserName + " " + user.UserPatronymic;
                switch (user.UserRole)
                {
                    case 1:
                        RoleTB.Text = "Роль: Администратор"; break;
                    case 2:
                        RoleTB.Text = "Роль: Клиент"; break;
                    case 3:
                        RoleTB.Text = "Роль: Менеджер"; break;
                }
            }
            else
            {
                FIOTB.Text = "Вы авторизованы как Гость";
                RoleTB.Text = "Роль: Гость";
            }

            // Вычисляем номер нового заказа (+1 к последнему в БД)
            var orders = Slavchenkov41Entities.GetContext().Order.ToList();
            newOrderID = orders.Any() ? orders.Max(o => o.OrderID) + 1 : 1;

            ComboType.SelectedIndex = 0;
            UpdateServices();
        }

        private void UpdateServices()
        {
            var currentServices = Slavchenkov41Entities.GetContext().Product.ToList();
            var allProducts = currentServices;

            if (ComboType.SelectedIndex == 1)
                currentServices = currentServices.Where(p => p.ProductDiscountAmount >= 0 && p.ProductDiscountAmount < 10).ToList();
            else if (ComboType.SelectedIndex == 2)
                currentServices = currentServices.Where(p => p.ProductDiscountAmount >= 10 && p.ProductDiscountAmount < 15).ToList();
            else if (ComboType.SelectedIndex == 3)
                currentServices = currentServices.Where(p => p.ProductDiscountAmount >= 15 && p.ProductDiscountAmount <= 100).ToList();

            currentServices = currentServices.Where(p => p.ProductName.ToLower().Contains(TBoxSearch.Text.ToLower())).ToList();

            if (RButtonDown.IsChecked == true)
                currentServices = currentServices.OrderByDescending(p => p.ProductCost).ToList();
            if (RButtonUp.IsChecked == true)
                currentServices = currentServices.OrderBy(p => p.ProductCost).ToList();

            ServiceListView.ItemsSource = currentServices;
            TBCount.Text = "Кол-во " + currentServices.Count + " из " + allProducts.Count;
        }

        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e) => UpdateServices();
        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateServices();
        private void RButtonUp_Checked(object sender, RoutedEventArgs e) => UpdateServices();
        private void RButtonDown_Checked(object sender, RoutedEventArgs e) => UpdateServices();

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (ServiceListView.SelectedIndex >= 0)
            {
                var prod = ServiceListView.SelectedItem as Product;
                if (prod == null) return;

                if (!selectedProducts.Any(p => p.ProductArticleNumber == prod.ProductArticleNumber))
                {
                    selectedProducts.Add(prod);
                }

                var existingOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
                if (existingOP == null)
                {
                    var newOrderProd = new OrderProduct
                    {
                        OrderID = newOrderID,
                        ProductArticleNumber = prod.ProductArticleNumber,
                        count = 1
                    };
                    selectedOrderProducts.Add(newOrderProd);
                }
                else
                {
                    existingOP.count++;
                }

                OrderBtn.Visibility = Visibility.Visible;
                ServiceListView.SelectedIndex = -1;
            }
        }

        private void OrderBtn_Click(object sender, RoutedEventArgs e)
        {
            OrderWindow orderWindow = new OrderWindow(selectedOrderProducts, selectedProducts, _currentUser, newOrderID);
            orderWindow.ShowDialog();

            // Если после закрытия окна заказа товаров не осталось (все удалили) или заказ сохранён
            if (selectedProducts.Count == 0)
            {
                OrderBtn.Visibility = Visibility.Collapsed;
                selectedOrderProducts.Clear();

                // Обновляем номер следующего заказа на случай нового заказа
                var orders = Slavchenkov41Entities.GetContext().Order.ToList();
                newOrderID = orders.Any() ? orders.Max(o => o.OrderID) + 1 : 1;
            }
        }
    }
}