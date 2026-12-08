namespace AssetAccounting.DTO
{
    public class AssetReportItem
    {
        public string InventoryNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal InitialCost { get; set; }
        public decimal ResidualValue { get; set; }
        public string Location { get; set; } = string.Empty;
    }
}
