namespace FunkoPop.Mvc.Models;

public record CarritoViewModel(IReadOnlyList<FunkoPop.Shared.Domain.CarritoItem> Items, int TotalItems, decimal Price);