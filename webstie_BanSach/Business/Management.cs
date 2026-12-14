using System.Collections.Generic;

namespace webstie_BanSach.Business
{
    public class ManagementRow
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public string Label { get; set; }
        public bool Active { get; set; }
        public decimal Amount { get; set; }
        public int? Limit { get; set; }
        public int Used { get; set; }
        public int Stars { get; set; }
    }

    public class Management
    {
        public string Title, ListAction, AddAction, EditAction;
        public List<ManagementRow> Rows;
        public ManagementRow Selected;
        public string Keyword, Status, Kind, From, To;
        public int Total, PageNumber, PageCount;
    }
}
