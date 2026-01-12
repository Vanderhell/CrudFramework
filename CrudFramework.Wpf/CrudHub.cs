using System;
using System.Collections.Generic;
using CrudFramework.Core.Services;

namespace CrudFramework.Wpf
{
    public class CrudHub
    {
        private readonly ICrudService _crudService;
        private readonly Dictionary<Type, object> _controllers = new Dictionary<Type, object>();
        private readonly LookupRegistry _lookups;

        public CrudHub(ICrudService crudService)
        {
            _crudService = crudService ?? throw new ArgumentNullException(nameof(crudService));
            _lookups = new LookupRegistry(_crudService);
        }

        public CrudController<T> For<T>() where T : new()
        {
            var type = typeof(T);
            if (!_controllers.TryGetValue(type, out var controller))
            {
                controller = new CrudController<T>(_crudService);
                _controllers[type] = controller;
            }
            return (CrudController<T>)controller;
        }

        public LookupRegistry Lookups => _lookups;
    }
}
