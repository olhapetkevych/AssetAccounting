using AssetAccounting.Core;
using AssetAccounting.DTO;
using AssetAccounting.Models;

namespace AssetAccounting.Services.Assets
{
    public static class DepreciationService
    {
        /// <summary>
        /// Головний метод-диспетчер для розрахунку амортизації за назвою методу
        /// </summary>
        public static List<DepreciationRecord> Calculate(string methodName, DepreciationParameters p)
        {
            ArgumentNullException.ThrowIfNull(p);

            return methodName switch
            {
                DepreciationMethodNames.StraightLine =>
                    CalculateStraightLine(p),

                DepreciationMethodNames.DecliningBalance =>
                    CalculateDecliningBalance(
                        p,
                        p.AnnualRate ?? throw new ArgumentException(
                            "Для методу зменшення залишкової вартості вкажіть річну норму (AnnualRate).",
                            nameof(p))),

                DepreciationMethodNames.AcceleratedDecliningBalance =>
                    CalculateAcceleratedDecliningBalance(
                        p,
                        p.AnnualRate ?? throw new ArgumentException(
                            "Для прискореного методу вкажіть річну норму (AnnualRate).",
                            nameof(p)),
                        p.AccelerationFactor),

                DepreciationMethodNames.SumOfYearsDigits =>
                    CalculateSumOfDigits(p),

                DepreciationMethodNames.UnitsOfProduction =>
                    CalculateUnitsOfProduction(
                        p,
                        p.TotalEstimatedUnits ?? throw new ArgumentException(
                            "Для виробничого методу вкажіть загальний плановий обсяг (TotalEstimatedUnits).",
                            nameof(p)),
                        p.UnitsPerPeriod),

                _ => throw new NotSupportedException($"Непідтримуваний метод амортизації: '{methodName}'.")
            };
        }

        public static List<DepreciationRecord> CalculateStraightLine(DepreciationParameters p)
        {
            ArgumentNullException.ThrowIfNull(p);

            if (p.UsefulLifeMonths <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(p),
                    $"Поле '{nameof(p.UsefulLifeMonths)}' (строк корисного використання) має бути більшим за нуль.");

            if (p.InitialCost < 0)
                throw new ArgumentException(
                    $"Поле '{nameof(p.InitialCost)}' (початкова вартість) не може бути від'ємним.",
                    nameof(p));

            if (p.SalvageValue < 0 || p.SalvageValue > p.InitialCost)
                throw new ArgumentException(
                    $"Поле '{nameof(p.SalvageValue)}' (ліквідаційна вартість) повинно бути в межах від 0 до початкової вартості.",
                    nameof(p));

            var result = new List<DepreciationRecord>();

            decimal depreciableAmount = p.InitialCost - p.SalvageValue;
            decimal baseMonthly = Math.Round(
                depreciableAmount / p.UsefulLifeMonths,
                2,
                MidpointRounding.AwayFromZero);

            decimal accumulated = 0m;

            for (int i = 1; i <= p.UsefulLifeMonths; i++)
            {
                decimal currentMonthly;

                if (i < p.UsefulLifeMonths)
                {
                    currentMonthly = baseMonthly;
                    accumulated += currentMonthly;
                }
                else
                {
                    // Останній місяць вирівнює накопичене так, щоб залишок точно дорівнював SalvageValue
                    currentMonthly = depreciableAmount - accumulated;
                    accumulated = depreciableAmount;
                }

                decimal remaining = p.InitialCost - accumulated;

                result.Add(new DepreciationRecord
                {
                    Period = p.StartDate.AddMonths(i - 1),
                    DepreciationAmount = currentMonthly,
                    RemainingValue = remaining
                });
            }

            return result;
        }

        public static List<DepreciationRecord> CalculateDecliningBalance(DepreciationParameters p, decimal annualRate)
        {
            ArgumentNullException.ThrowIfNull(p);

            if (p.UsefulLifeMonths <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(p),
                    $"Поле '{nameof(p.UsefulLifeMonths)}' (строк корисного використання) має бути більшим за нуль.");

            if (annualRate <= 0m || annualRate > 1m)
                throw new ArgumentOutOfRangeException(nameof(annualRate), "Річна норма амортизації повинна бути в діапазоні (0, 1].");

            var result = new List<DepreciationRecord>();
            decimal currentBookValue = p.InitialCost;
            decimal monthlyRate = annualRate / 12m;

            for (int i = 1; i <= p.UsefulLifeMonths; i++)
            {
                decimal maxAllowedDepreciation = Math.Max(0m, currentBookValue - p.SalvageValue);
                decimal rawAmount = currentBookValue * monthlyRate;
                decimal amount = Math.Round(
                    Math.Min(rawAmount, maxAllowedDepreciation),
                    2,
                    MidpointRounding.AwayFromZero);

                if (i == p.UsefulLifeMonths)
                    amount = maxAllowedDepreciation;

                currentBookValue -= amount;

                result.Add(new DepreciationRecord
                {
                    Period = p.StartDate.AddMonths(i - 1),
                    DepreciationAmount = amount,
                    RemainingValue = currentBookValue
                });
            }

            return result;
        }

        public static List<DepreciationRecord> CalculateAcceleratedDecliningBalance(
            DepreciationParameters p,
            decimal annualRate,
            decimal accelerationFactor = 2m)
        {
            if (accelerationFactor <= 0m)
                throw new ArgumentOutOfRangeException(nameof(accelerationFactor), "Коефіцієнт прискорення повинен бути більшим за нуль.");

            return CalculateDecliningBalance(p, annualRate * accelerationFactor);
        }

        public static List<DepreciationRecord> CalculateSumOfDigits(DepreciationParameters p)
        {
            ArgumentNullException.ThrowIfNull(p);

            if (p.UsefulLifeMonths <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(p),
                    $"Поле '{nameof(p.UsefulLifeMonths)}' (строк корисного використання) має бути більшим за нуль.");

            var result = new List<DepreciationRecord>();
            decimal depreciableAmount = p.InitialCost - p.SalvageValue;
            long totalDigits = (long)p.UsefulLifeMonths * (p.UsefulLifeMonths + 1) / 2;

            decimal accumulated = 0m;

            for (int i = 1; i <= p.UsefulLifeMonths; i++)
            {
                decimal amount;
                if (i < p.UsefulLifeMonths)
                {
                    int weight = p.UsefulLifeMonths - i + 1;
                    amount = Math.Round(
                        depreciableAmount * weight / totalDigits,
                        2,
                        MidpointRounding.AwayFromZero);
                    accumulated += amount;
                }
                else
                {
                    amount = depreciableAmount - accumulated;
                    accumulated = depreciableAmount;
                }

                result.Add(new DepreciationRecord
                {
                    Period = p.StartDate.AddMonths(i - 1),
                    DepreciationAmount = amount,
                    RemainingValue = p.InitialCost - accumulated
                });
            }

            return result;
        }

        public static List<DepreciationRecord> CalculateUnitsOfProduction(
            DepreciationParameters p,
            decimal totalEstimatedUnits,
            IReadOnlyList<decimal> unitsPerPeriod)
        {
            ArgumentNullException.ThrowIfNull(p);
            ArgumentNullException.ThrowIfNull(unitsPerPeriod);

            if (totalEstimatedUnits <= 0m)
                throw new ArgumentOutOfRangeException(nameof(totalEstimatedUnits), "Загальний плановий обсяг має бути більшим за нуль.");

            var result = new List<DepreciationRecord>();
            decimal depreciableAmount = p.InitialCost - p.SalvageValue;
            decimal ratePerUnit = depreciableAmount / totalEstimatedUnits;

            decimal accumulated = 0m;

            for (int i = 0; i < unitsPerPeriod.Count; i++)
            {
                if (unitsPerPeriod[i] < 0m)
                    throw new ArgumentOutOfRangeException(nameof(unitsPerPeriod), "Обсяг виробітку за період не може бути від'ємним.");

                decimal remainingDepreciable = depreciableAmount - accumulated;
                decimal amount;

                if (i == unitsPerPeriod.Count - 1)
                {
                    amount = remainingDepreciable;
                }
                else
                {
                    amount = Math.Round(
                        unitsPerPeriod[i] * ratePerUnit,
                        2,
                        MidpointRounding.AwayFromZero);
                    if (amount > remainingDepreciable)
                        amount = remainingDepreciable;
                }

                accumulated += amount;

                result.Add(new DepreciationRecord
                {
                    Period = p.StartDate.AddMonths(i),
                    DepreciationAmount = amount,
                    RemainingValue = p.InitialCost - accumulated
                });
            }

            return result;
        }
    }
}