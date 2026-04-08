
using System;
using System.Collections.Generic;
using System.Linq;

namespace LegacyRenewalApp
{
    public interface IPaymentFeeStrategy
    {
        bool AppliesTo(string paymentMethod);
        (decimal Fee, string Note) Calculate(decimal baseForFee);
    }
    public class CardPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "CARD";
        public (decimal, string) Calculate(decimal baseForFee) => (baseForFee * 0.02m, "card payment fee; ");
    }
    public class BankTransferStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "BANK_TRANSFER";
        public (decimal, string) Calculate(decimal baseForFee) => (baseForFee * 0.01m, "bank transfer fee; ");
    }
    public class PayPalStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "PAYPAL";
        public (decimal, string) Calculate(decimal baseForFee) => (baseForFee * 0.035m, "paypal fee; ");
    }
    public class InvoicePaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "INVOICE";
        public (decimal, string) Calculate(decimal baseForFee) => (0m, "invoice payment; ");
    }
    public interface IPaymentFeeCalculator
    {
        (decimal Fee, string Note) CalculateFee(string paymentMethod, decimal baseForFee);
    }
    public class PaymentFeeCalculator : IPaymentFeeCalculator
    {
        private readonly IEnumerable<IPaymentFeeStrategy> _strategies;

        public PaymentFeeCalculator(IEnumerable<IPaymentFeeStrategy> strategies)
        {
            _strategies = strategies;
        }

        public (decimal Fee, string Note) CalculateFee(string paymentMethod, decimal baseForFee)
        {
            var strategy = _strategies.FirstOrDefault(s => s.AppliesTo(paymentMethod));
            if (strategy == null) throw new ArgumentException("Unsupported payment method");
            
            return strategy.Calculate(baseForFee);
        }
    }
}