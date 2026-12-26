// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.DomainPrimitives.Financial;

/// <summary>
/// Specifies the period distribution mode for financial amortization schedules.
/// </summary>
public enum AmortizationMode
{
    /// <summary>
    /// Distributes the principal equally across monthly periods, reconciling residual rounding differences in the final period.
    /// </summary>
    Linear = 0,

    /// <summary>
    /// Distributes the principal proportionally to exact calendar days within each period, reconciling residual rounding differences in the final period.
    /// </summary>
    Proportional = 1
}
