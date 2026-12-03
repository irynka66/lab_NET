using System.ComponentModel.DataAnnotations;

namespace Travels.Models;

public class Expense
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Оберіть поїздку")]
    public int TripId { get; set; }
    public Trip? Trip { get; set; }

    [Required(ErrorMessage = "Вкажіть, на що витрачено кошти")]
    [StringLength(150)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1_000_000, ErrorMessage = "Сума має бути більшою за 0")]
    public decimal Amount { get; set; }

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}