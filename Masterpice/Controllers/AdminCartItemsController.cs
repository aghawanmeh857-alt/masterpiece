using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;

[Authorize(Roles = "Admin")]
public class AdminCartItemsController : CartItemsControllerBase
{
    public AdminCartItemsController(ApplicationDbContext context) : base(context, manageAllCarts: true)
    {
    }
}
