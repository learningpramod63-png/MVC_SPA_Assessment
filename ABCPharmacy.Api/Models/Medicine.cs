namespace ABCPharmacy.Api.Models;

public sealed class Medicine
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateOnly ExpiryDate { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public string Brand { get; set; } = "";
}
