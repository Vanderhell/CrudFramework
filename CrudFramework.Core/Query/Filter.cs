namespace CrudFramework.Core.Query
{
    public class Filter
    {
        public string Column { get; set; }
        public FilterOp Op { get; set; }
        public object Value { get; set; }

        public Filter(string column, FilterOp op, object value)
        {
            Column = column;
            Op = op;
            Value = value;
        }
    }
}
