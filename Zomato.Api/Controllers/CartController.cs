using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Zomato.Application.Cart;

namespace Zomato.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "CustomerOnly")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _service;

        public CartController(ICartService service)
        {
            _service = service;
        }

        // GET: /api/cart/current?restaurantId={id}
        [HttpGet("current")]
        [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get([FromQuery] Guid restaurantId, CancellationToken ct)
        {
            var userId = GetUserId();
            var cart = await _service.GetAsync(userId, restaurantId, ct);
            return Ok(cart);
        }

        // POST: /api/cart/items
        [HttpPost("items")]
        [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AddItem([FromBody] AddItemRequest request, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var cart = await _service.AddItemAsync(userId, request, ct);
                return Ok(cart);
            }
            catch (InvalidOperationException ex)
            {
                // e.g., cross-restaurant conflict, invalid qty, item unavailable, restaurant closed
                return BadRequest(new { error = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
        }

        // PUT: /api/cart/items/{cartItemId}
        [HttpPut("items/{cartItemId:guid}")]
        [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateItem([FromRoute] Guid cartItemId, [FromBody] UpdateItemRequest request, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var cart = await _service.UpdateItemAsync(userId, cartItemId, request, ct);
                return Ok(cart);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // DELETE: /api/cart/items/{cartItemId}
        [HttpDelete("items/{cartItemId:guid}")]
        [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveItem([FromRoute] Guid cartItemId, CancellationToken ct)
        {
            try
            {
                var userId = GetUserId();
                var cart = await _service.RemoveItemAsync(userId, cartItemId, ct);
                return Ok(cart);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // DELETE: /api/cart/clear?restaurantId={id}
        [HttpDelete("clear")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Clear([FromQuery] Guid restaurantId, CancellationToken ct)
        {
            var userId = GetUserId();
            await _service.ClearAsync(userId, restaurantId, ct);
            return NoContent();
        }

        private Guid GetUserId()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub")
                      ?? User.FindFirstValue(ClaimTypes.Name);
            return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
        }
    }
}
