using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using CrudFramework.Core.Results;
using CrudFramework.Core.Services;

namespace CrudFramework.Wpf
{
    public class CrudController<T> : INotifyPropertyChanged where T : new()
    {
        private readonly ICrudService _crudService;
        private ObservableCollection<T> _list;
        private T _current;
        private T _selected;
        private ObservableCollection<ValidationIssue> _errors;
        private bool _isBusy;

        public event PropertyChangedEventHandler PropertyChanged;

        public CrudController(ICrudService crudService)
        {
            _crudService = crudService ?? throw new ArgumentNullException(nameof(crudService));
            _list = new ObservableCollection<T>();
            _errors = new ObservableCollection<ValidationIssue>();

            LoadCommand = new AsyncRelayCommand(Load);
            NewCommand = new AsyncRelayCommand(New);
            SaveCommand = new AsyncRelayCommand(Save);
            DeleteCommand = new AsyncRelayCommand(Delete);
            RefreshCommand = new AsyncRelayCommand(Refresh);
        }

        public ObservableCollection<T> List
        {
            get => _list;
            set
            {
                if (_list != value)
                {
                    _list = value;
                    OnPropertyChanged();
                }
            }
        }

        public T Selected
        {
            get => _selected;
            set
            {
                if (!Equals(_selected, value))
                {
                    _selected = value;
                    OnPropertyChanged();
                }
            }
        }

        public T Current
        {
            get => _current;
            set
            {
                if (!Equals(_current, value))
                {
                    _current = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<ValidationIssue> Errors
        {
            get => _errors;
            set
            {
                if (_errors != value)
                {
                    _errors = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    OnPropertyChanged();
                }
            }
        }

        public ICommand LoadCommand { get; }
        public ICommand NewCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand RefreshCommand { get; }

        public async Task RefreshAsync()
        {
            await Load();
        }

        public void ReplaceList(System.Collections.Generic.IReadOnlyList<T> items)
        {
            List = new ObservableCollection<T>(items);
        }

        private async Task Load()
        {
            try
            {
                IsBusy = true;
                var items = await _crudService.List<T>();
                List = new ObservableCollection<T>(items);
                if (List.Count > 0)
                {
                    Selected = List.First();
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task New()
        {
            try
            {
                IsBusy = true;
                Current = new T();
                Errors.Clear();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task Save()
        {
            try
            {
                IsBusy = true;
                Errors.Clear();

                var result = await _crudService.Save(Current);
                if (result.Ok)
                {
                    if (result.WasCreated)
                    {
                        List.Add(result.Entity);
                    }
                    else
                    {
                        var index = List.IndexOf(Current);
                        if (index >= 0)
                        {
                            List[index] = result.Entity;
                        }
                    }
                    Current = result.Entity;
                }
                else
                {
                    if (result.Errors != null)
                    {
                        foreach (var error in result.Errors)
                        {
                            Errors.Add(error);
                        }
                    }
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task Delete()
        {
            try
            {
                IsBusy = true;
                Errors.Clear();

                if (Selected != null)
                {
                    var result = await _crudService.Delete<T>(Selected);
                    if (result.Ok)
                    {
                        List.Remove(Selected);
                        Current = default(T);
                    }
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task Refresh()
        {
            await Load();
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
