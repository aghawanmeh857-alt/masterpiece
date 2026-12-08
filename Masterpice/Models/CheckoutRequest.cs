namespace Masterpice.Models;

public sealed record CheckoutItem(string Kind, int Id);
public sealed record CheckoutRequest(CheckoutItem[] Items, decimal? AmountUsd);
