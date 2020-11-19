namespace Gheytaran.Models
{
    public enum ShortLinkType
    {
        Blog,
        Product
    }

    public enum TagType
    {
        Blog,
        Product
    }

    public enum OrderStatus
    {
        Initial,
        PaymentDone,
        Proccessing,
        Sent,
        Completed,
        Unverified
    }

    public enum PromoCodeType
    {
        Percent,
        Amount
    }
}
