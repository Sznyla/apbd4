
using System;
using System.Text;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IBillingGateway _billingGateway;
        private readonly IDiscountCalculator _discountCalculator;
        private readonly ISupportFeeCalculator _supportFeeCalculator;
        private readonly IPaymentFeeCalculator _paymentFeeCalculator;
        private readonly ITaxCalculator _taxCalculator;

     
        public SubscriptionRenewalService() : this(
            new CustomerRepository(),
            new SubscriptionPlanRepository(),
            new BillingGatewayAdapter(),
            new DiscountCalculator(),
            new SupportFeeCalculator(),
            new PaymentFeeCalculator(new IPaymentFeeStrategy[] 
            { 
                new CardPaymentStrategy(), new BankTransferStrategy(), new PayPalStrategy(), new InvoicePaymentStrategy() 
            }),
            new TaxCalculator())
        {
        }
        public SubscriptionRenewalService(
            ICustomerRepository customerRepository,
            ISubscriptionPlanRepository planRepository,
            IBillingGateway billingGateway,
            IDiscountCalculator discountCalculator,
            ISupportFeeCalculator supportFeeCalculator,
            IPaymentFeeCalculator paymentFeeCalculator,
            ITaxCalculator taxCalculator)
        {
            _customerRepository = customerRepository;
            _planRepository = planRepository;
            _billingGateway = billingGateway;
            _discountCalculator = discountCalculator;
            _supportFeeCalculator = supportFeeCalculator;
            _paymentFeeCalculator = paymentFeeCalculator;
            _taxCalculator = taxCalculator;
        }

        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            ValidateInputs(customerId, planCode, seatCount, paymentMethod);

            string normalizedPlanCode = planCode.Trim().ToUpperInvariant();
            string normalizedPaymentMethod = paymentMethod.Trim().ToUpperInvariant();

            var customer = _customerRepository.GetById(customerId);
            var plan = _planRepository.GetByCode(normalizedPlanCode);

            if (!customer.IsActive)
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");

            var notesBuilder = new StringBuilder();
            
            decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;
            
            var (discountAmount, discountNotes) = _discountCalculator.CalculateDiscount(customer, plan, seatCount, baseAmount, useLoyaltyPoints);
            notesBuilder.Append(discountNotes);

            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notesBuilder.Append("minimum discounted subtotal applied; ");
            }

            var (supportFee, supportNotes) = _supportFeeCalculator.Calculate(normalizedPlanCode, includePremiumSupport);
            notesBuilder.Append(supportNotes);

            var (paymentFee, paymentNotes) = _paymentFeeCalculator.CalculateFee(normalizedPaymentMethod, subtotalAfterDiscount + supportFee);
            notesBuilder.Append(paymentNotes);

            decimal taxRate = _taxCalculator.GetTaxRate(customer.Country);
            decimal taxBase = subtotalAfterDiscount + supportFee + paymentFee;
            decimal taxAmount = taxBase * taxRate;
            
            decimal finalAmount = taxBase + taxAmount;
            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notesBuilder.Append("minimum invoice amount applied; ");
            }
            
            var invoice = BuildInvoice(customerId, normalizedPlanCode, normalizedPaymentMethod, seatCount, customer.FullName, 
                baseAmount, discountAmount, supportFee, paymentFee, taxAmount, finalAmount, notesBuilder.ToString().Trim());
            
            _billingGateway.SaveInvoice(invoice);
            SendNotification(customer, normalizedPlanCode, invoice.FinalAmount);

            return invoice;
        }

        private static void ValidateInputs(int customerId, string planCode, int seatCount, string paymentMethod)
        {
            if (customerId <= 0) throw new ArgumentException("Customer id must be positive");
            if (string.IsNullOrWhiteSpace(planCode)) throw new ArgumentException("Plan code is required");
            if (seatCount <= 0) throw new ArgumentException("Seat count must be positive");
            if (string.IsNullOrWhiteSpace(paymentMethod)) throw new ArgumentException("Payment method is required");
        }

        private RenewalInvoice BuildInvoice(int customerId, string planCode, string paymentMethod, int seatCount, string customerName,
            decimal baseAmount, decimal discount, decimal support, decimal paymentFee, decimal tax, decimal final, string notes)
        {
            return new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{planCode}",
                CustomerName = customerName,
                PlanCode = planCode,
                PaymentMethod = paymentMethod,
                SeatCount = seatCount,
                BaseAmount = Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(discount, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(support, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(paymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(tax, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(final, 2, MidpointRounding.AwayFromZero),
                Notes = notes,
                GeneratedAt = DateTime.UtcNow
            };
        }

        private void SendNotification(Customer customer, string planCode, decimal finalAmount)
        {
            if (string.IsNullOrWhiteSpace(customer.Email)) return;

            string subject = "Subscription renewal invoice";
            string body = $"Hello {customer.FullName}, your renewal for plan {planCode} has been prepared. Final amount: {finalAmount:F2}.";
            _billingGateway.SendEmail(customer.Email, subject, body);
        }
    }
}