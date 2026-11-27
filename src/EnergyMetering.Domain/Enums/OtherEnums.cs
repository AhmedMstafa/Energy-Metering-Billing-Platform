namespace EnergyMetering.Domain.Enums;

public enum ReadingType
{
    CumulativeKwh,
    IntervalKwh
}

public enum LineItemType
{
    EnergyCharge,
    FixedCustomerFee,
    AdjustmentCorrection
}

public enum PaymentMatchType
{
    Automatic,
    Manual
}

public enum AdjustmentStatus
{
    CreditNoteQueued,
    DebitNoteQueued
}
