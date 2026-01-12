using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Services;

namespace CrudFramework.Wpf
{
    public class LookupRegistry
    {
        private readonly ICrudService _crudService;
        private readonly Dictionary<Type, Dictionary<string, ObservableCollection<object>>> _lookups = new Dictionary<Type, Dictionary<string, ObservableCollection<object>>>();

        public LookupRegistry(ICrudService crudService)
        {
            _crudService = crudService;
        }

        public async Task<ObservableCollection<object>> GetLookup<TTarget>(string displayPropertyName) where TTarget : new()
        {
            var targetType = typeof(TTarget);
            var lookupKey = $"{targetType.Name}_{displayPropertyName}";

            if (!_lookups.ContainsKey(targetType))
            {
                _lookups[targetType] = new Dictionary<string, ObservableCollection<object>>();
            }

            var typeLookups = _lookups[targetType];
            if (!typeLookups.ContainsKey(displayPropertyName))
            {
                var items = await _crudService.List<TTarget>();
                typeLookups[displayPropertyName] = new ObservableCollection<object>(items.Cast<object>());
            }

            return typeLookups[displayPropertyName];
        }

        public void Clear()
        {
            _lookups.Clear();
        }

        public void ClearType<T>() where T : new()
        {
            _lookups.Remove(typeof(T));
        }
    }
}
