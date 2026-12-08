using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;

[Authorize(Policy = "SaeiMember")]
public class CartItemsController : CartItemsControllerBase
{
    public CartItemsController(ApplicationDbContext context) : base(context, manageAllCarts: false)
    {
    }
}
