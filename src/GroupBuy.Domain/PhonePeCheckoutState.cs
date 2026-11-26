namespace GroupBuy.Domain;

public enum PhonePeCheckoutState
{
    NotStarted = 0,
    Initiating = 1,
    Ready = 2,
    Unknown = 3,
    Closed = 4
}