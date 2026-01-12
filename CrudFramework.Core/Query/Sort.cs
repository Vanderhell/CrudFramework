namespace CrudFramework.Core.Query
{
    public class Sort
    {
        public string Column { get; set; }
        public bool Desc { get; set; }

        public Sort(string column, bool desc)
        {
            Column = column;
            Desc = desc;
        }
    }
}
