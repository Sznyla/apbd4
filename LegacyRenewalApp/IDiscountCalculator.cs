using System.Text;

namespace LegacyRenewalApp
{
    public interface IDiscountCalculator
    {
        (decimal DiscountAmount, string Notes) CalculateDiscount(Customer customer, SubscriptionPlan plan, int seatCount, decimal baseAmount, bool useLoyaltyPoints);
    }

    public class DiscountCalculator : IDiscountCalculator
    {
        public (decimal, string) CalculateDiscount(Customer customer, SubscriptionPlan plan, int seatCount, decimal baseAmount, bool useLoyaltyPoints)
        {
            decimal discount = 0m;
            var notes = new StringBuilder();

         
            if (customer.Segment == "Silver") { discount += baseAmount * 0.05m; notes.Append("silver discount; "); }
            else if (customer.Segment == "Gold") { discount += baseAmount * 0.10m; notes.Append("gold discount; "); }
            else if (customer.Segment == "Platinum") { discount += baseAmount * 0.15m; notes.Append("platinum discount; "); }
            else if (customer.Segment == "Education" && plan.IsEducationEligible) { discount += baseAmount * 0.20m; notes.Append("education discount; "); }

          
            if (customer.YearsWithCompany >= 5) { discount += baseAmount * 0.07m; notes.Append("long-term loyalty discount; "); }
            else if (customer.YearsWithCompany >= 2) { discount += baseAmount * 0.03m; notes.Append("basic loyalty discount; "); }

           
            if (seatCount >= 50) { discount += baseAmount * 0.12m; notes.Append("large team discount; "); }
            else if (seatCount >= 20) { discount += baseAmount * 0.08m; notes.Append("medium team discount; "); }
            else if (seatCount >= 10) { discount += baseAmount * 0.04m; notes.Append("small team discount; "); }

         
            if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
            {
                int pointsToUse = customer.LoyaltyPoints > 200 ? 200 : customer.LoyaltyPoints;
                discount += pointsToUse;
                notes.Append($"loyalty points used: {pointsToUse}; ");
            }

            return (discount, notes.ToString());
        }
    }
    public interface ISupportFeeCalculator
    {
        (decimal Fee, string Notes) Calculate(string planCode, bool includePremiumSupport);
    }

    public class SupportFeeCalculator : ISupportFeeCalculator
    {
        public (decimal, string) Calculate(string planCode, bool includePremiumSupport)
        {
            if (!includePremiumSupport) return (0m, string.Empty);

            decimal fee = planCode switch
            {
                "START" => 250m,
                "PRO" => 400m,
                "ENTERPRISE" => 700m,
                _ => 0m
            };
            return (fee, "premium support included; ");
        }
    }
}