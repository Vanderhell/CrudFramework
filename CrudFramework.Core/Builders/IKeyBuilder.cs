namespace CrudFramework.Core.Builders
{
    public interface IKeyBuilder<T>
    {
        IKeyBuilder<T> Column(string columnName);
        IKeyBuilder<T> AutoIncrement();
    }
}
