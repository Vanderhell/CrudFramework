using CrudFramework.Core;
using CrudFramework.Core.Query;
using CrudFramework.DemoWpf.Data;
using CrudFramework.DemoWpf.Models;
using CrudFramework.DemoWpf.ViewModels;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace CrudFramework.DemoWpf
{
    public partial class MainWindow : Window
    {
        private MainVm Vm => (MainVm)DataContext;

        public MainWindow()
        {
            InitializeComponent();

            DataContext = new MainVm(App.Framework);

            Loaded += async (_, __) =>
            {
                try
                {
                    // initial loads
                    await Vm.CustomerController.RefreshAsync();
                    await Vm.OrderController.RefreshAsync();
                    await Vm.TagController.RefreshAsync();

                    // load lookup lists
                    await EnsureLookups();

                    // fill tags listboxes
                    await ReloadTagUi();
                    await RefreshReports();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Demo requires entity registration: {ex.Message}", "Demo Notice");
                }
            };
        }

        private async Task EnsureLookups()
        {
            var customers = await Vm.Framework.List<Customer>();
            CbOrderCustomer.ItemsSource = customers;
        }

        private async void ApplyCustomerQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var spec = BuildCustomerSpecFromUi();
                var list = await Vm.Framework.List<Customer>(spec);

                // Replace controller list content
                Vm.CustomerController.ReplaceList(list);

                await ReloadTagUi();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Query error");
            }
        }

        private async void ClearCustomerQuery_Click(object sender, RoutedEventArgs e)
        {
            TbCustNameContains.Text = "";
            CbCustActiveOnly.IsChecked = false;
            TbMinAge.Text = "";
            TbMaxAge.Text = "";
            CbCustSort.SelectedIndex = 0;
            TbTake.Text = "50";
            TbSkip.Text = "0";

            await Vm.CustomerController.RefreshAsync();
            await ReloadTagUi();
        }

        private QuerySpec BuildCustomerSpecFromUi()
        {
            var spec = new QuerySpec();

            int take;
            if (int.TryParse(TbTake.Text, out take) && take > 0) spec.Take = take;

            int skip;
            if (int.TryParse(TbSkip.Text, out skip) && skip >= 0) spec.Skip = skip;

            var name = (TbCustNameContains.Text ?? "").Trim();
            if (name.Length > 0)
                spec.Filters.Add(new Filter("Name", FilterOp.Contains, name));

            if (CbCustActiveOnly.IsChecked == true)
                spec.Filters.Add(new Filter("IsActive", FilterOp.Eq, 1));

            int minAge;
            if (int.TryParse(TbMinAge.Text, out minAge))
                spec.Filters.Add(new Filter("Age", FilterOp.Ge, minAge));

            int maxAge;
            if (int.TryParse(TbMaxAge.Text, out maxAge))
                spec.Filters.Add(new Filter("Age", FilterOp.Le, maxAge));

            // sort
            switch (CbCustSort.SelectedIndex)
            {
                case 0: spec.Sorts.Add(new Sort("Name", false)); break;
                case 1: spec.Sorts.Add(new Sort("Name", true)); break;
                case 2: spec.Sorts.Add(new Sort("Age", false)); break;
                case 3: spec.Sorts.Add(new Sort("Age", true)); break;
                case 4: spec.Sorts.Add(new Sort("CreatedAt", true)); break;
                default: spec.Sorts.Add(new Sort("Name", false)); break;
            }

            return spec;
        }

        private async void RefreshReports_Click(object sender, RoutedEventArgs e)
        {
            await RefreshReports();
        }

        private async Task RefreshReports()
        {
            var sb = new StringBuilder();

            // Customers counts
            var totalCustomers = await Vm.Framework.Count<Customer>(null);

            var activeSpec = new QuerySpec();
            activeSpec.Filters.Add(new Filter("IsActive", FilterOp.Eq, 1));
            var activeCustomers = await Vm.Framework.Count<Customer>(activeSpec);

            sb.AppendLine($"Customers total: {totalCustomers}");
            sb.AppendLine($"Customers active: {activeCustomers}");

            // Min/Max age
            var minAge = await Vm.Framework.Min<Customer, int>(x => x.Age, null);
            var maxAge = await Vm.Framework.Max<Customer, int>(x => x.Age, null);
            sb.AppendLine($"Age min: {minAge}");
            sb.AppendLine($"Age max: {maxAge}");

            // Orders sum/avg
            var sumOrders = await Vm.Framework.Sum<Order>(x => (decimal)x.Total, null);
            var avgOrders = await Vm.Framework.Avg<Order>(x => (decimal)x.Total, null);
            sb.AppendLine($"Orders sum total: {sumOrders}");
            sb.AppendLine($"Orders avg total: {avgOrders}");

            TbReports.Text = sb.ToString();
        }

        // ---------------- N:M join table demo ----------------

        private async Task ReloadTagUi()
        {
            // All tags
            var tags = await Vm.Framework.List<Tag>(new QuerySpec { Take = 500, Skip = 0, Sorts = { new Sort("Name", false) } });
            LbAllTags.ItemsSource = tags;

            await ReloadAssignedTagsForSelectedCustomer();
        }

        private async Task ReloadAssignedTagsForSelectedCustomer()
        {
            var cust = Vm.CustomerController.Selected;
            if (cust == null || cust.Id <= 0)
            {
                LbAssignedTags.ItemsSource = new List<Tag>();
                return;
            }

            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "demo.db");
            var list = new List<Tag>();

            using (var con = new SqliteConnection($"Data Source={dbPath}"))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
SELECT t.Id, t.Name
FROM Tags t
JOIN CustomerTags ct ON ct.TagId = t.Id
WHERE ct.CustomerId = @cid
ORDER BY t.Name ASC;";
                    cmd.Parameters.AddWithValue("@cid", cust.Id);

                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Tag
                            {
                                Id = r.GetInt32(0),
                                Name = r.GetString(1)
                            });
                        }
                    }
                }
            }

            LbAssignedTags.ItemsSource = list;
        }

        private async void AddTag_Click(object sender, RoutedEventArgs e)
        {
            var cust = Vm.CustomerController.Selected;
            var tag = LbAllTags.SelectedItem as Tag;

            if (cust == null || cust.Id <= 0 || tag == null) return;

            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "demo.db");
            using (var con = new SqliteConnection($"Data Source={dbPath}"))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "INSERT OR IGNORE INTO CustomerTags(CustomerId,TagId) VALUES(@c,@t);";
                    cmd.Parameters.AddWithValue("@c", cust.Id);
                    cmd.Parameters.AddWithValue("@t", tag.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            await ReloadAssignedTagsForSelectedCustomer();
        }

        private async void RemoveTag_Click(object sender, RoutedEventArgs e)
        {
            var cust = Vm.CustomerController.Selected;
            var tag = LbAssignedTags.SelectedItem as Tag;

            if (cust == null || cust.Id <= 0 || tag == null) return;

            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "demo.db");
            using (var con = new SqliteConnection($"Data Source={dbPath}"))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM CustomerTags WHERE CustomerId=@c AND TagId=@t;";
                    cmd.Parameters.AddWithValue("@c", cust.Id);
                    cmd.Parameters.AddWithValue("@t", tag.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            await ReloadAssignedTagsForSelectedCustomer();
        }

        // When selection changes in DataGrid (Customers), update tags UI
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            _ = ReloadAssignedTagsForSelectedCustomer();
        }
    }
}
