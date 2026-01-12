using CrudFramework.Core;
using CrudFramework.DemoWpf.Models;
using CrudFramework.Wpf;

namespace CrudFramework.DemoWpf.ViewModels
{
    public class MainVm
    {
        public CrudHub Crud { get; }
        public Core.CrudFramework Framework { get; }

        public CrudController<Customer> CustomerController { get; }
        public CrudController<Order> OrderController { get; }
        public CrudController<Tag> TagController { get; }

        public MainVm(Core.CrudFramework fw)
        {
            Framework = fw;
            Crud = new CrudHub(fw);

            CustomerController = Crud.For<Customer>();
            OrderController = Crud.For<Order>();
            TagController = Crud.For<Tag>();
        }
    }
}
