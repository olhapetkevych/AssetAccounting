namespace AssetAccounting.DTO
{
    public class DepreciationParameters
    {
        public decimal InitialCost { get; set; }
        public decimal SalvageValue { get; set; }
        public int UsefulLifeMonths { get; set; }
        public DateTime StartDate { get; set; }

        #region додаткові поля для інших (не прямолінійий) методів амортизації
        // Для зменшення залишкової вартості та прискореного зменшення (наприклад, 0.20 = 20% річних)
        public decimal? AnnualRate { get; set; }
        public decimal AccelerationFactor { get; set; } = 2m;

        // Для виробничого методу
        public decimal? TotalEstimatedUnits { get; set; }
        public List<decimal> UnitsPerPeriod { get; set; } = [];
        #endregion
    }
}
